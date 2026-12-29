#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Bewohner der Inseln: wer sie sind, wo sie wohnen und was sie zu jeder Uhrzeit tun. Der Ort eines Bewohners ist eine reine Funktion der Weltzeit. Server und Spieler rechnen deshalb dasselbe aus,</summary>
public sealed class SimFolk : RefCounted
{
	public const long IDLE=0,WALK=1,RUN=2,WAVE=9,CHOP=11,SIT=12,FISH=13,TEND=14,TALK=15,CHEER=16,STRUM=17;
	public const long GUARD=0,FISHER=GUARD+1,ELDER=FISHER+1,COOK=ELDER+1,WOODCUTTER=COOK+1,GARDENER=WOODCUTTER+1,WATER=GARDENER+1,CARPENTER=WATER+1,GATHERER=CARPENTER+1,NETS=GATHERER+1,CHILD=NETS+1,MINER=CHILD+1,TRADER=MINER+1,SAILOR=TRADER+1,SMITH=SAILOR+1,MINSTREL=SMITH+1;
	public static Var B=>script(typeof(SimBook));
	public const double PACE=1.45;
	// Weg rund um das Feuer und Abstand der Sitzplätze.
	public const double RING=3.3;
	public const double SEAT=2.42;
	public const long CROWD=12;
	// Nummern im Gespräch: 0.. Bewohner, 100.. Nachbarn mit dem Leuchtfeuer, 200.. Händler am Markt,
	public const long NEIGHBOR=100;
	public const long VENDOR=200;
	// 300.. eigene Mitarbeiter im Werfthafen (Gewerk * 4 + Platz), 400.. Deckmannschaft, 500.. Gäste im Schankraum.
	public const long STAFF=300;
	public const long CREW=400;
	public const long GUEST=500;
	public static readonly Var JOBS=A(A("Wächterin","Wächter"),A("Fischerin","Fischer"),A("Älteste","Ältester"),A("Köchin","Koch"),A("Holzfällerin","Holzfäller"),A("Gärtnerin","Gärtner"),A("Wasserträgerin","Wasserträger"),A("Bootsbauerin","Bootsbauer"),A("Sammlerin","Sammler"),A("Netzflickerin","Netzflicker"),A("Kind","Kind"),A("Bergfrau","Bergmann"),A("Händlerin","Händler"),A("Matrosin","Matrose"),A("Schmiedin","Schmied"),A("Sängerin","Spielmann"));
	public static readonly Var WOMEN=A("Anouk","Berta","Carla","Dilara","Edda","Frieda","Greta","Hilde","Ilka","Jette","Kaja","Lene","Merle","Nuria","Oda","Pia","Rosa","Svea","Thea","Ulla","Wanda","Zita","Amal","Romy");
	public static readonly Var MEN=A("Arne","Bosse","Cosmo","Dario","Emil","Fiete","Gunnar","Hauke","Ilja","Joris","Knut","Levi","Matti","Nils","Okko","Pepe","Quirin","Rasmus","Sami","Tjark","Udo","Vito","Malik","Henk");
	// Wenige feste Gestalten: Ihre Modelle werden einmal gebaut und auf jeder Insel wiederverwendet.
	public static readonly Var LOOKS_W=A(A(2,0,1,1,0,2,0,2),A(0,2,2,2,1,6,0,2),A(3,0,1,2,3,0,0,1),A(1,3,2,1,4,3,0,2),A(4,0,2,2,7,3,0,1),A(0,4,1,2,2,6,0,2),A(1,1,2,1,5,1,0,1));
	public static readonly Var LOOKS_M=A(A(1,1,1,1,2,1,1,0),A(3,0,2,2,5,3,2,0),A(0,3,1,2,4,6,1,1),A(2,1,2,1,1,3,2,0),A(4,0,1,2,6,0,0,0),A(0,4,2,2,0,7,2,1),A(1,0,4,2,3,5,1,0));
	// Kopfbedeckung je Beruf: 0 Dreispitz, 1 Kopftuch, 2 offenes Haar, 3 Zylinder, 4 Federhut, 5 Strohhut, 6 Kochmütze.
	public static readonly Var HAT_FOR=A(1,5,2,6,1,5,2,1,5,2,2,1,3,0,1,4);
	public static readonly Var VENDOR_LOOKS=A(A(2,1,1,1,1,3,0,2,1),A(3,0,2,2,0,1,2,0,0),A(1,2,0,0,2,3,1,1,1),A(4,0,4,3,7,3,0,2,0));

	public SimFolk()
	{
	}
	public static SimFolk New()=>new SimFolk();

	public static Var neighbor_look(Var port,Var j)
	{
		port=toint(port);j=toint(j);
		Var look=A(A(2,0,1,1,0,2,0,2),A(3,1,2,2,5,3,1,0),A(1,2,4,0,1,3,0,1))[j].duplicate();
		look[0]=(look[0]+port)%5;
		look[4]=(look[4]+port)%8;
		look.append((j!=1?((Var)1):((Var)0)));
		return look;
	}

	public static Var _name(Var id,Var i,Var female)
	{
		id=toint(id);i=toint(i);female=tobool(female);
		Var list=(T(female)?WOMEN:MEN);
		return list[posmod(id*7+i*11+toint(id/24.0)*5,list.size())];
	}

	public static Var _person(Var id,Var i,Var job,Var rng)
	{
		id=toint(id);i=toint(i);job=toint(job);
		Var female=rng.randf()<0.5;
		Var looks=(T(female)?LOOKS_W:LOOKS_M);
		Var look=looks[rng.randi()%looks.size()].duplicate();
		Var size=rng.randf_range(0.92,1.05);
		if(job==CHILD){
			size=rng.randf_range(0.62,0.72);
			look[6]=0;
		}
		else if(job==ELDER){
			look[1]=4;
			size=0.93;
		}
		look[2]=HAT_FOR[job];
		look.append((T(female)?((Var)1):((Var)0)));
		return D("i",i,"name",_name(id,i,female),"female",female,"job",job,"title",JOBS[job][(T(female)?((Var)0):((Var)1))],"look",look,"size",size,"mood",rng.randi()%4,"day",A());
	}

	// Alle Bewohner einer Insel. Läuft am Ende von Chart._populate, auch im Hintergrund.
	public static Var settle(Var world,Var a)
	{
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=world.world_seed*31+a.id*7919+5;
		a.folk=(a.kind==0?_port(world,a,rng):_village(world,a,rng));
		return default;
	}

	public static Var title(Var person)
	{
		return person.name_+" · "+person.title_;
	}

	public static Var _free(Var world,Var a,Var from,Var to)
	{
		Var steps=maxi(1,ceili(from.distance_to(to)/0.75));
		Var last=world.land(a,from);
		for(long _i=1,_ie=L(steps+1);_i<_ie;_i++){
			Var i=_i;
			Var p=from.lerp(to,tofloat(i)/steps);
			Var y=world.land(a,p);
			if(y<0.06||absf(y-last)>0.72||world.resolve(p,0.4)!=p)return tobool(false);
			last=y;
		}
		return tobool(true);
	}

	// Weg vom Ring um das Feuer zu einem Ziel, notfalls durch eine Lücke zwischen den Häusern. Leer ohne freien Weg.
	public static Var _branch(Var world,Var a,Var target)
	{
		Var c=a.plaza;
		Var dir=c.direction_to(target);
		if(T(_free(world,a,c+dir*RING,target)))return Pack2(Pack2(A(c+dir*RING,target)));
		foreach(Var turn in Iter(A(0.3,-0.3,0.6,-0.6,0.95,-0.95,1.35,-1.35,1.8,-1.8))){
			Var side=dir.rotated(turn);
			Var gate=c+side*14.2;
			if(T(_free(world,a,c+side*RING,gate))&&T(_free(world,a,gate,target)))return Pack2(Pack2(A(c+side*RING,gate,target)));
		}
		return Pack2(Pack2());
	}

	public static Var _reversed(Var path)
	{
		path=Pack2(path);
		Var @out=path.duplicate();
		@out.reverse();
		return Pack2(@out);
	}

	// Bogen auf dem Ring um das Feuer, ohne Anfangspunkt.
	public static Var _around(Var c,Var from,Var to)
	{
		Var @out=Pack2();
		Var start=((from-c)).angle();
		Var turn=angle_difference(start,((to-c)).angle());
		Var steps=ceili(absf(turn)/0.5);
		for(long _i=1,_ie=L(steps+1);_i<_ie;_i++){
			Var i=_i;
			@out.append(c+Vector2.RIGHT.rotated(start+turn*i/steps)*RING);
		}
		return Pack2(@out);
	}

	public static Var _length(Var path)
	{
		path=Pack2(path);
		Var sum=0.0;
		for(long _i=1,_ie=L(path.size());_i<_ie;_i++){
			Var i=_i;
			sum+=path[i-1].distance_to(path[i]);
		}
		return tofloat(sum);
	}

	// Stelle nach s Metern: [Ort, Richtung].
	public static Var _along(Var path,Var s)
	{
		path=Pack2(path);s=tofloat(s);
		for(long _i=1,_ie=L(path.size());_i<_ie;_i++){
			Var i=_i;
			Var step=path[i-1].distance_to(path[i]);
			if(s<=step||i==path.size()-1){
				Var dir=path[i-1].direction_to(path[i]);
				return A(path[i-1]+dir*minf(s,step),dir);
			}
			s-=step;
		}
		return A(path[0],Vector2.UP);
	}

	// Weg vom Punkt s auf einem Zweig zurück zum Ring.
	public static Var _homeward(Var branch,Var s)
	{
		branch=Pack2(branch);s=tofloat(s);
		Var @out=Pack2(A(_along(branch,s)[0]));
		Var sum=0.0;
		Var marks=A(0.0);
		for(long _i=1,_ie=L(branch.size());_i<_ie;_i++){
			Var i=_i;
			sum+=branch[i-1].distance_to(branch[i]);
			marks.append(sum);
		}
		for(long _i2=L(branch.size()-1),_i2e=-1;_i2>_i2e;_i2+=-1){
			Var i2=_i2;
			if(marks[i2]<s-0.01)@out.append(branch[i2]);
		}
		return Pack2(@out);
	}

	public static Var _village(Var world,Var a,Var rng)
	{
		Var c=a.plaza;
		Var @out=(c.distance_to(a.p)>1.0?((c-a.p)).normalized():Vector2.DOWN);
		Var shops=_workplaces(world,a,@out);
		Var count=clampi(a.homes.size()+toint(a.r/42.0)+1,5,9);
		Var doors=A();
		foreach(Var home in Iter(a.homes)){
			Var dir=c.direction_to(home[0]);
			doors.append(Pack2(A(c+dir*RING,home[0]-dir*3.35)));
		}
		if(T(doors.is_empty()))doors.append(Pack2(A(c-@out*RING,c-@out*6.0)));
		Var jobs=A(GUARD,ELDER,FISHER,COOK);
		foreach(Var kind in Iter(A(CARPENTER,GARDENER,WOODCUTTER,WATER,GATHERER,MINER,NETS,TRADER))){
			if(T(shops.has(kind)))jobs.append(kind);
		}
		Var first=jobs.slice(0,3);
		Var rest=jobs.slice(3);
		// Fisher-Yates mit eigenem Zufall: Jede Insel hat andere Berufe.
		for(long _i=L(rest.size()-1),_ie=0;_i>_ie;_i+=-1){
			Var i=_i;
			Var j=rng.randi_range(0,i);
			Var keep=rest[i];
			rest[i]=rest[j];
			rest[j]=keep;
		}
		jobs=first+rest;
		Var children=(count<7?((Var)1):((Var)2));
		Var folk=A();
		foreach(Var i2 in Iter(count)){
			Var job=(i2>=count-children?((Var)CHILD):jobs[i2%jobs.size()]);
			Var person=_person(a.id,i2,job,rng);
			Var spot=TAU*toint(i2/2)/4.0+PI*0.25+(T(i2%2)?((Var)0.2):((Var)(-0.2)));
			if(i2>=8)spot=PI*0.5;
			Var way=Vector2.RIGHT.rotated(spot);
			person.seat_=D("branch",Pack2(A(c+way*RING,c+way*SEAT)),"yaw",SimBook.heading(-way),"act",SIT);
			Var door=doors[i2%doors.size()];
			person.door=D("branch",door,"yaw",SimBook.heading(door[1].direction_to(c)),"act",CHEER);
			_timetable(a,person,shops,rng);
			folk.append(person);
		}
		return folk;
	}

	// Arbeitsplätze im Umkreis des Dorfes: Beruf -> Liste von {branch, yaw, act, hold}.
	public static Var _workplaces(Var world,Var a,Var @out)
	{
		Var c=a.plaza;
		Var shops=D();
		Var offer=Lam(_q5=>{Var job=Arg(_q5,0);Var place=Arg(_q5,1);Var look_at=Arg(_q5,2);Var act=Arg(_q5,3);Var hold=Arg(_q5,4);
			if(T(shops.has(job))&&shops[job].size()>=2)return (Var)false;
			Var branch=_branch(world,a,place);
			if(T(branch.is_empty()))return (Var)false;
			if(!T(shops.has(job)))shops[job]=A();
			shops[job].append(D("branch",branch,"yaw",SimBook.heading(place.direction_to(look_at)),"act",act,"hold",hold));
			return (Var)true;
			});
		foreach(Var item in Iter(a.wares)){
			Var p=item[1];
			Var front=p.direction_to(c);
			{
				Var t1_=item[0];
				if(t1_=="Well")offer.call(WATER,p+front*1.5,p,TEND,9.0);
				else if(t1_=="Rack")offer.call(NETS,p+front*1.35,p,TEND,34.0);
				else if(t1_=="Firewood")offer.call(WOODCUTTER,p+front*1.25,p,CHOP,26.0);
				else if(t1_=="Garden")offer.call(GARDENER,p+front*1.75,p,TEND,38.0);
				else if(t1_=="Rowboat")offer.call(CARPENTER,p+front*1.75,p,CHOP,30.0);
				else if(t1_=="Cart")offer.call(TRADER,p+front*1.6,p,TEND,22.0);
			}
		}
		// Angler stehen am Wasser, die Wache auf dem Strand daneben.
		foreach(Var turn in Iter(A(0.12,-0.3,0.42,-0.62,0.8,-0.95))){
			Var dir=@out.rotated(turn);
			for(long _k=0,_ke=34;_k<_ke;_k++){
				Var k=_k;
				Var p2=c+dir*(9.0+k*0.6);
				Var y=world.land(a,p2);
				if(y>0.34)continue;
				if(y>0.1)offer.call(FISHER,p2,p2+dir*5.0,FISH,64.0);
				break;
			}
		}
		foreach(Var turn2 in Iter(A(0.72,-0.72,1.05,-1.05,1.35,-1.35))){
			foreach(Var reach in Iter(A(19.0,15.5))){
				Var p3=c+@out.rotated(turn2)*reach;
				if(world.land(a,p3)>0.35&&T(offer.call(GUARD,p3,p3+@out*9.0,IDLE,24.0)))break;
			}
		}
		// Rohstoffe der Insel werden auch wirklich geerntet.
		Var near=A();
		foreach(Var n in Iter(a.nodes_)){
			if(n[0]<4){
				Var gap=n[1].distance_to(c);
				if(gap>13.0&&gap<52.0)near.append(A(gap,n[0],n[1]));
			}
		}
		near.sort_custom(Lam(_q28=>{Var p4=Arg(_q28,0);Var q=Arg(_q28,1);return (Var)(p4[0]<q[0]);}));
		foreach(Var n2 in Iter(near.slice(0,7))){
			Var job2=A(WOODCUTTER,MINER,GATHERER,GATHERER)[n2[1]];
			Var place2=n2[2]+n2[2].direction_to(c)*1.35;
			offer.call(job2,place2,n2[2],(n2[1]>1?((Var)TEND):((Var)CHOP)),24.0);
		}
		return shops;
	}

	// Tagesablauf: Liste von {start, leg, total, rest, work, hide}. Alle Zeiten in Minuten der Weltuhr (eine je Sekunde).
	public static Var _timetable(Var a,Var person,Var shops,Var rng)
	{
		Var late=rng.randf_range(-16.0,16.0);
		Var seat=person.seat_;
		Var door=person.door;
		Var table=A();
		{
			Var t2_=person.job;
			if(t2_==GUARD)table=A(A(430.0,door,true),A(870.0,_pick(shops,GUARD,0),false),A(1215.0,seat,false));
			else if(t2_==ELDER)table=A(A(450.0+late,seat,false),A(1335.0+late,door,true));
			else if(t2_==COOK)table=A(A(340.0,door,false),A(362.0,D("stir",true),false),A(1290.0+late,door,true));
			else if(t2_==CHILD){
				table=A(A(435.0+late,D("play",true),false),A(720.0,seat,false),A(790.0+late,D("play",true),false),A(1100.0,seat,false),A(1215.0+late,door,true));
			}
			else{
				table=A(A(350.0+late,door,false),A(392.0+late,_pick(shops,person.job,0),false),A(715.0+late,seat,false),A(792.0+late,_pick(shops,person.job,1),false),A(1085.0+late,seat,false),A(1300.0+late,door,true));
			}
		}
		foreach(Var _row in Iter(table)){
			Var row=_row;
			if(T(row[1].is_empty()))row[1]=seat;
		}
		// Der Weg zum nächsten Ort beginnt dort, wo die vorige Beschäftigung endet.
		Var phases=A();
		foreach(Var i in Iter(table.size())){
			Var next=table[(i+1)%table.size()][0];
			phases.append(D("start",table[i][0],"span",fposmod(next-table[i][0],SimBook.DAY),"place",table[i][1],"hide",table[i][2]));
		}
		foreach(Var i2 in Iter(phases.size()))_plan(a,person,phases[i2],phases[i2-1]);
		person.day=phases;
		return default;
	}

	public static Var _pick(Var shops,Var job,Var i)
	{
		job=toint(job);i=toint(i);
		if(!T(shops.has(job))){
			foreach(Var other in Iter(A(GATHERER,FISHER,WOODCUTTER,NETS))){
				if(T(shops.has(other)))return shops[other][i%shops[other].size()];
			}
			return D();
		}
		return shops[job][i%shops[job].size()];
	}

	public static Var _plan(Var a,Var person,Var phase,Var before)
	{
		Var c=a.plaza;
		Var from=_leave(a,person,before);
		Var place=phase.place_;
		Var leg=from;
		if(T(place.has("play"))||T(place.has("stir"))){
			// Spielende Kinder laufen um das Feuer, die Köchin steht am Kessel.
			Var angle=((from[-1]-c)).angle();
			phase.angle_=angle;
			phase.leg=leg;
			phase.total=_length(leg);
			return default;
		}
		leg.append_array(_around(c,leg[-1],place.branch[0]));
		leg.append_array(place.branch.slice(1));
		phase.leg=leg;
		phase.total=_length(leg);
		if(T(place.has("hold")))phase.reach=_length(place.branch);
		return default;
	}

	// Weg vom Endpunkt der vorigen Beschäftigung zurück zum Ring um das Feuer.
	public static Var _leave(Var a,Var person,Var before)
	{
		Var c=a.plaza;
		Var place=before.place_;
		if(T(place.has("play"))){
			// Der Kreis der Kinder endet immer an derselben Stelle: _play führt sie rechtzeitig dorthin.
			return Pack2(Pack2(A(c+Vector2.RIGHT.rotated(_play_end(person))*_circle(person),c+Vector2.RIGHT.rotated(_play_end(person))*RING)));
		}
		if(T(place.has("stir"))){
			Var way=Vector2.RIGHT.rotated(_stir_end(person));
			return Pack2(Pack2(A(c+way*1.75,c+way*RING)));
		}
		if(T(place.has("hold"))){
			Var branch=place.branch;
			Var reach=_length(branch);
			Var s=_shift(before.span-before.total/PACE,reach,place.hold_)[0];
			return Pack2(_homeward(branch,s));
		}
		return Pack2(_reversed(place.branch));
	}

	// Arbeitstakt: arbeiten, zum Dorfplatz tragen, ablegen, zurückgehen. Liefert [Stelle auf dem Zweig, was gerade geschieht].
	public static Var _shift(Var e,Var reach,Var hold)
	{
		e=tofloat(e);reach=tofloat(reach);hold=tofloat(hold);
		if(e<0.0)return A(reach,0);
		Var walk=reach/PACE;
		Var m=fposmod(e,hold+walk*2.0+4.5);
		if(m<hold)return A(reach,0);
		m-=hold;
		if(m<walk)return A(reach-m*PACE,1);
		m-=walk;
		if(m<4.5)return A(0.0,2);
		return A((m-4.5)*PACE,3);
	}

	public static Var _circle(Var person)
	{
		return tofloat(4.35+0.45*(person.i%2));
	}

	public static Var _play_end(Var person)
	{
		return tofloat(PI*0.5+person.i*0.8);
	}

	public static Var _stir_end(Var person)
	{
		return tofloat(PI*0.25+person.i*0.3);
	}

	public static Var _port(Var world,Var a,Var rng)
	{
		Var folk=A();
		Var jobs=A(SAILOR,TRADER,FISHER,CARPENTER,SMITH,COOK,SAILOR,WOODCUTTER,GARDENER,TRADER,MINER,SAILOR);
		foreach(Var i in Iter(CROWD)){
			Var person=_person(a.id,i,jobs[(i+a.id)%jobs.size()],rng);
			person.lane=i;
			folk.append(person);
		}
		// Zwei Grüppchen plaudern am Straßenrand, ein Spielmann musiziert, Kinder toben auf einem freien Fleck.
		for(long _pair=0,_paire=2;_pair<_paire;_pair++){
			Var pair=_pair;
			Var spot=_clearing(world,a,1.25,A(3.0,-3.0)[pair],rng);
			if(spot==Vector2.INF)continue;
			for(long _side=0,_sidee=2;_side<_sidee;_side++){
				Var side=_side;
				Var way=Vector2.RIGHT.rotated(pair*1.1+PI*side);
				Var person2=_person(a.id,folk.size(),A(TRADER,ELDER,SAILOR,COOK)[pair*2+side],rng);
				person2.stand_=D("p",spot+way*0.62,"yaw",SimBook.heading(-way),"act",TALK,"beat",side);
				folk.append(person2);
			}
		}
		Var stage=_clearing(world,a,0.9,3.2,rng);
		if(stage!=Vector2.INF){
			Var person3=_person(a.id,folk.size(),MINSTREL,rng);
			person3.stand_=D("p",stage,"yaw",SimBook.heading(stage.direction_to(Vec2(a.p.x,stage.y))),"act",STRUM,"beat",2);
			folk.append(person3);
		}
		Var yard=_clearing(world,a,2.5,7.0,rng);
		if(yard!=Vector2.INF){
			for(long _i2=0,_i2e=2;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var person4=_person(a.id,folk.size(),CHILD,rng);
				person4.game_=D("p",yard,"r",1.9,"start",PI*i2);
				folk.append(person4);
			}
		}
		return folk;
	}

	// Freier Fleck nahe der Hauptstraße.
	public static Var _clearing(Var world,Var a,Var radius,Var side,Var rng)
	{
		radius=tofloat(radius);side=tofloat(side);
		for(long _k=0,_ke=46;_k<_ke;_k++){
			Var k=_k;
			Var p=a.p+Vec2(side+signf(side)*(k%4)*0.9,a.r*rng.randf_range(0.02,0.66));
			Var y=world.land(a,p);
			if(y<0.8||world.resolve(p,radius)!=p)continue;
			Var good=true;
			for(long _i=0,_ie=8;_i<_ie;_i++){
				Var i=_i;
				Var q=p+Vector2.RIGHT.rotated(TAU*i/8.0)*radius;
				if(world.resolve(q,0.42)!=q||absf(world.land(a,q)-y)>0.5)good=false;
			}
			for(long _i2=0,_i2e=3;_i2<_i2e;_i2++){
				Var i2=_i2;
				if(SimBook.doorstep(a,i2).distance_to(p)<radius+1.5)good=false;
			}
			foreach(Var person in Iter(a.get("spots",A()))){
				if(person.distance_to(p)<radius+2.4)good=false;
			}
			if(!T(good))continue;
			if(!T(a.has("spots")))a.spots=A();
			a.spots.append(p);
			return p;
		}
		return Vector2.INF;
	}

	// [Ort, Blickrichtung, Tätigkeit, im Haus, trägt etwas]. clock ist die Uhrzeit, age die Weltzeit in Sekunden.
	public static Var where(Var a,Var person,Var clock,Var age)
	{
		clock=tofloat(clock);age=tofloat(age);
		if(T(person.has("haul")))return SimStaff.where(person,age);
		if(T(person.has("lane")))return _stroll(a,person,age);
		if(T(person.has("stand"))){
			Var s=person.stand_;
			Var act=s.act;
			if(act==TALK&&fposmod(age*0.21+s.beat*0.5,1.0)>0.52)act=IDLE;
			if(act==STRUM&&fposmod(age,37.0)>29.0)act=IDLE;
			return A(s.p,s.yaw,act,false,false);
		}
		if(T(person.has("game"))){
			Var g=person.game_;
			Var turn=_romp(age+3.0,g.start_,g.r);
			return A(g.p+Vector2.RIGHT.rotated(turn[0])*g.r,SimBook.heading(Vector2.RIGHT.rotated(turn[0]+PI*0.5)),turn[1],false,false);
		}
		Var phase=person.day[-1];
		foreach(Var entry in Iter(person.day)){
			if(entry.start_<=clock)phase=entry;
		}
		Var e=fposmod(clock-phase.start_,SimBook.DAY);
		Var place=phase.place_;
		Var pace=PACE*(person.job==CHILD?((Var)1.35):((Var)1.0));
		Var s2=e*pace;
		if(s2<phase.total){
			Var step=_along(phase.leg,s2);
			return A(step[0],SimBook.heading(step[1]),(person.job==CHILD?((Var)RUN):((Var)WALK)),false,false);
		}
		Var rest=e-phase.total/pace;
		Var left=phase.span-e;
		Var c=a.plaza;
		if(T(place.has("play"))){
			Var reach=_circle(person);
			// In den letzten Sekunden läuft das Kind zu der Stelle, an der sein Heimweg beginnt.
			Var spin=_romp(minf(rest,rest+left-10.0),phase.angle_,reach);
			Var angle=spin[0];
			Var way=1.0;
			if(left<10.0){
				Var turn2=angle_difference(angle,_play_end(person));
				angle+=turn2*smoothstep(10.0,0.5,left);
				way=signf(turn2);
				spin[1]=RUN;
			}
			Var away=lerpf(RING,reach,smoothstep(0.0,2.0,rest));
			return A(c+Vector2.RIGHT.rotated(angle)*away,SimBook.heading(Vector2.RIGHT.rotated(angle+PI*0.5*way)),spin[1],false,false);
		}
		if(T(place.has("stir"))){
			Var angle2=phase.angle_+0.5*sin(minf(rest,rest+left-14.0)*0.045);
			Var blend=smoothstep(14.0,2.0,left);
			angle2+=angle_difference(angle2,_stir_end(person))*blend;
			Var way2=Vector2.RIGHT.rotated(angle2);
			Var moving=blend>0.0&&blend<1.0;
			return A(c+way2*lerpf(RING,1.75,smoothstep(0.0,2.0,rest)),SimBook.heading(-way2),(T(moving)?((Var)WALK):(fposmod(rest,21.0)<15.0?((Var)TEND):((Var)IDLE))),false,false);
		}
		if(T(place.has("hold"))){
			Var turn3=_shift(rest,phase.reach,place.hold_);
			Var spot=_along(place.branch,turn3[0]);
			{
				Var t3_=turn3[1];
				if(t3_==0)return A(spot[0],place.yaw,place.act,false,false);
				else if(t3_==1)return A(spot[0],SimBook.heading(-spot[1]),WALK,false,person.job!=GUARD);
				else if(t3_==2)return A(spot[0],SimBook.heading(spot[0].direction_to(c)),(person.job!=GUARD?((Var)TEND):((Var)WAVE)),false,false);
			}
			return A(spot[0],SimBook.heading(spot[1]),WALK,false,false);
		}
		return A(place.branch[-1],place.yaw,place.act,phase.hide_,false);
	}

	// Kinder rennen zehn Sekunden im Kreis und hüpfen dann fünf Sekunden auf der Stelle.
	public static Var _romp(Var t,Var start,Var reach)
	{
		t=tofloat(t);start=tofloat(start);reach=tofloat(reach);
		Var part=fposmod(t,15.0);
		Var angle=start+(floorf(t/15.0)*10.0+minf(part,10.0))*2.7/reach;
		return A(angle,(part<10.0?((Var)RUN):((Var)CHEER)));
	}

	public static Var _stroll(Var a,Var person,Var age)
	{
		age=tofloat(age);
		Var j=person.lane;
		Var span=a.r*0.74;
		Var cycle=span*2.0+6.0;
		Var step=fposmod(age*1.52+j*cycle/CROWD+a.id*0.72,cycle);
		Var outbound=step<span+3.0;
		Var progress=(T(outbound)?step:step-span-3.0);
		Var crossing=smoothstep(span,span+3.0,progress);
		Var side=(T(outbound)?((Var)1.0):((Var)(-1.0)));
		Var loc=Vec2(side*(1.23-crossing*2.46+0.23*sin(j*3.2+age*0.47)),a.r*0.36+side*(minf(progress,span)-span*0.5));
		return A(a.p+loc,(T(outbound)?PI:((Var)0.0))+crossing*PI,WALK,false,false);
	}

	// Nächster Bewohner in Reichweite: [Nummer, Abstand] oder leer.
	public static Var nearest(Var a,Var p,Var clock,Var age,Var reach)
	{
		clock=tofloat(clock);age=tofloat(age);reach=tofloat(reach);
		Var best=A();
		if(!T(a.has("folk"))||a.kind!=0&&p.distance_squared_to(a.plaza)>4900.0)return best;
		foreach(Var person in Iter(a.folk)){
			Var spot=where(a,person,clock,age);
			if(T(spot[3]))continue;
			Var gap=spot[0].distance_to(p);
			if(gap<reach){
				reach=gap;
				best=A(person.i,gap);
			}
		}
		return best;
	}
}
}
