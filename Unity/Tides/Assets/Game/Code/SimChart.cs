#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimChart : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const double STEP=500.0;
	public const long SPAN=14;
	public static readonly Var REGIONS=A("Silberne Fjorde","Saphirmeer","Sonnensteppe","Smaragdwildnis","Bernsteinsee","Säulen von Jade","Aschengürtel","Korallenkranz","Sturmklippen");
	public static readonly Var REGION_INFO=A("Nadelwälder und Granit","Weiße Strände und Buchten","Rote Felsnadeln und Oasen","Dichter Regenwald","Handelsrouten und Piratenhäfen","Jadetempel und Kalkstein","Lava und Basaltsäulen","Flache Riffe und Perlenbänke","Windschiefe Bäume und hohe Klippen");
	public static readonly Var ZONE_BIAS=A(5,4,5,2,1,1,3,4,5);
	public static readonly Var BIG_NAMES=A("Nordlicht-Feste","Isla Celeste","Rotes Labyrinth","Das Grüne Herz","Krone der Gezeiten","Palast der Drachen","Feuerschlund","Paradies der Taucher","Zitadelle der Winde");
	public static readonly Var OUTPOST=A("San ","Port ","Küste von ","Kap ","Reede von ","Puerto ","Hafen von ","Bahía ");
	public static readonly Var KINDS=A("Freihafen","Tempelinsel","Palmendschungel","Vulkaninsel","Korallenbucht","Klippeninsel");
	public static readonly Var PREFIX=A("Mond","Tiger","Felsen","Drachen","Kranich","Adler","Kupfer","Zwillings","Nebel","Smaragd","Dämmer","Aschen","Salz","Sirenen","Geister","Glas","Muschel","Sturm","Delphin","Spiegel","Königs","Sternen","Libellen","Wind","Knochen","Korallen","Zucker","Brand","Perlen","Schlangen","Raben","Flammen","Sichel","Phönix","Silber","Gold");
	public static readonly Var SUFFIX=A("zahn","bucht","riff","insel","klippe","kap","hort","wacht","krone","fels","hafen","strand","spitze","feste","sand","kamm","grund","bruch","kessel","auge");
	public static readonly Var PORTS=A("Sonnenkai","Port Azura","Salzwacht","Kap Amara","Jademündung","Puerto Cielo","Eisenbucht","Neu Miramar","Perlenhafen","Fort Aurelia","Port Safran","Freistatt","Westwind","Calypso","Alta Mar","Honigkap","Lotoskai","Sternenbastion","Tortuga Verde","Königswacht","Port Levante","Palmenruh","Frühlingskai","Magnetfels","Ankergrund");
	public static readonly Var STALLS=A("Handelskontor","Werft","Auftragstafel","Gildenhaus");
	public static readonly Var NODES=A("Treibholz","Erzader","Sisal","Kokospalme","Perlauster","Wrack","Schatztruhe","Schmugglerlager");
	// Platz, den ein Dorf eben braucht, und die Entfernung, ab der wieder das natürliche Gelände gilt.
	public const double VILLAGE_FLAT=12.5;
	public const double VILLAGE_EDGE=25.0;
	// Breiteste Stelle samt Untiefen und Werftsteg. Zwischen zwei Inseln bleibt immer eine Fahrrinne.
	public const double CHANNEL=58.0;
	// Beim letzten Wachsen bleibt mehr offenes Wasser zwischen den Inseln.
	public const double SEAWAY=95.0;
	// Werftsteg: zweiter Steg nach Ostsüdost. Links und rechts davon liegt je eine Helling.
	public const double YARD_ANGLE=0.44;
	public const double YARD_HALF=1.6;
	// Hellingbecken links und rechts vom Werftsteg. Schiffe fahren hier nicht hinein.
	public const double SLIP_NEAR=3.5;
	public const double SLIP_FAR=43.0;
	public const double SLIP_WIDE=10.4;
	public Var islands=A();
	public Var ports=A();
	public Var cells=D();
	public Var world_seed=0;
	public Var obstacles=D();
	public Var my_rng=(Var)new RandomNumberGenerator();
	public Var landmarks=A();
	public Var loaded=D();
	public Var planned=D();
	public Var sites=D();
	public Var tide_mask=(Var)new FastNoiseLite();
	public Var scatter_rng=(Var)new RandomNumberGenerator();
	// Im laufenden Spiel entstehen Häuser, Pflanzen und Hindernisse einer Insel im Hintergrund.
	public Var threaded=false;
	public Var drafts=D();

	public SimChart()
	{
	}
	public static SimChart New(){var o=new SimChart();o._init();return o;}
	public static SimChart New(Var p0){var o=new SimChart();o._init(p0);return o;}
	public static SimChart New(Var p0,Var p1){var o=new SimChart();o._init(p0,p1);return o;}

	// The ring coordinate selects a district and a stable island ID. Physical coordinates
	// follow seeded volcanic ridges with open passages through the troughs.
	public Var _reserve_site(Var p,Var r)
	{
		r=tofloat(r);
		Var key=Vec2i(((p/620.0)).floor());
		if(!In(key,sites))sites[key]=A();
		sites[key].append(Vec3(p.x,p.y,r));
		return default;
	}

	public Var _has_water(Var p,Var r)
	{
		r=tofloat(r);
		Var key=Vec2i(((p/620.0)).floor());
		for(long _y=L(key.y-1),_ye=L(key.y+2);_y<_ye;_y++){
			Var y=_y;
			for(long _x=L(key.x-1),_xe=L(key.x+2);_x<_xe;_x++){
				Var x=_x;
				Var other=Vec2i(x,y);
				if(!In(other,sites))continue;
				foreach(Var q in Iter(sites[other])){
					Var needed=(r+q.z)*1.31+54.0;
					if((q.x-p.x)*(q.x-p.x)+(q.y-p.y)*(q.y-p.y)<needed*needed)return tobool(false);
				}
			}
		}
		return tobool(true);
	}

	public Var _site(Var p,Var r,Var id,Var landmark,Var port)
	{
		r=tofloat(r);id=toint(id);landmark=tobool(landmark);port=tobool(port);
		if(id<6){
			_reserve_site(p,r);
			return p;
		}
		Var best=-INF;
		Var chosen=p;
		Var zone=region(p*SimBook.SCALE_SEA);
		Var reach=SimBook.EDGE/SimBook.SCALE_SEA-r*1.325-42.0;
		Var rounds=0;
		Var candidates=0;
		while(candidates<5&&rounds<130){
			rounds+=1;
			Var span=(T(port)?((Var)476.0):((Var)835.0))+rounds*11.4;
			if(T(landmark))span=443.0+rounds*8.0;
			Var test=p+Vector2.RIGHT.rotated(scatter_rng.randf()*TAU)*sqrt(scatter_rng.randf())*span;
			if(rounds>72&&!T(landmark))test=Vec2(scatter_rng.randf_range(-reach,reach),scatter_rng.randf_range(-reach,reach));
			if(maxf(absf(test.x),absf(test.y))>reach||test.length()<277+r)continue;
			if(T(landmark)&&region(test*SimBook.SCALE_SEA)!=zone)continue;
			if(!T(_has_water(test,r)))continue;
			candidates+=1;
			Var noise=tide_mask.get_noise_2dv(test);
			Var score=noise*0.93+scatter_rng.randf()*0.37-test.distance_to(p)*0.00029;
			if(score>best){
				best=score;
				chosen=test;
			}
		}
		assert(candidates>0,"No navigable location for island "+str(id));
		_reserve_site(chosen,r);
		return chosen;
	}

	// Größe der Inseln an Land. Die Mittelpunkte stehen vorher fest und bleiben in alten Spielständen gültig.
	// former ist die Größe bis Version 1.6. grown ist die Größe, die jede Insel bekommt, wenn ringsum Platz ist.
	public static Var former(Var r,Var kind,Var landmark)
	{
		r=tofloat(r);kind=toint(kind);landmark=tobool(landmark);
		if(T(landmark))return tofloat(r);
		return tofloat(r+minf(r,80.0)*(kind==0?((Var)0.36):((Var)0.46)));
	}

	public static Var grown(Var r,Var kind,Var landmark)
	{
		r=tofloat(r);kind=toint(kind);landmark=tobool(landmark);
		if(T(landmark))return tofloat(r*1.2);
		return tofloat(r+minf(r,80.0)*(kind==0?((Var)0.92):((Var)1.05)));
	}

	public static Var girth(Var r,Var kind)
	{
		r=tofloat(r);kind=toint(kind);
		return tofloat((kind==0?maxf(r*1.18,r+SLIP_FAR+4.0):r*1.284));
	}

	// Dritte Größe: Inseln ohne Hafen werden noch einmal deutlich größer und bekommen im Inneren besondere Orte.
	// Häfen und die neun großen Inseln bleiben, wie sie sind.
	public const double WIDEST=250.0;
	public static Var broad(Var r,Var kind,Var landmark)
	{
		Var before=grown(r,kind,landmark);
		if(T(landmark)||kind==0)return before;
		return tofloat(maxf(before,minf(r+minf(r,80.0)*1.95,WIDEST)));
	}

	// Alle Inseln wachsen gleich stark. Wo zwei zu eng liegen, wachsen beide nur so weit, dass die Fahrrinne frei bleibt.
	public Var _grow(Var seeds)
	{
		_stretch(seeds,"r1","r2",CHANNEL);
		foreach(Var _s in Iter(seeds)){
			Var s=_s;
			s.r2=s.r;
			s.r3=maxf(s.r,s.r3);
		}
		_stretch(seeds,"r2","r3",SEAWAY);
		return default;
	}

	void _stretch(Var seeds,string from,string to,double channel)
	{
		Var grid=D();
		var share=new double[(int)seeds.size().I];
		System.Array.Fill(share,1.0);
		foreach(Var s in Iter(seeds)){
			Var cell=Vec2i(((s.p/1024.0)).floor());
			for(long y=L(cell.y-1),ye=L(cell.y+2);y<ye;y++){
				for(long x=L(cell.x-1),xe=L(cell.x+2);x<xe;x++){
					foreach(Var t in Iter(grid.get(Vec2i(x,y),A()))){
						double room=s.p.distance_to(t.p).R-channel;
						double small=girth(s[from],s.k).R+girth(t[from],t.k).R;
						double large=girth(s[to],s.k).R+girth(t[to],t.k).R;
						if(large<=room||large<=small)continue;
						double fit=System.Math.Max(0,System.Math.Min(1,(room-small)/(large-small)));
						int i=(int)s.id.I,j=(int)t.id.I;
						share[i]=System.Math.Min(share[i],fit);
						share[j]=System.Math.Min(share[j],fit);
					}
				}
			}
			if(!T(grid.has(cell)))grid[cell]=A();
			grid[cell].append(s);
		}
		foreach(Var _s2 in Iter(seeds)){
			Var s2=_s2;
			s2.r=lerpf(s2[from],s2[to],share[(int)s2.id.I]);
		}
	}

	public static Var region(Var pos)
	{
		return toint(clampi(floori((pos.y+SimBook.EDGE)/(SimBook.EDGE*2/3)),0,2)*3+clampi(floori((pos.x+SimBook.EDGE)/(SimBook.EDGE*2/3)),0,2));
	}

	public static Var square(Var pos)
	{
		Var col=clampi(floori((pos.x+SimBook.EDGE)/(SimBook.EDGE*2)*24),0,23);
		Var row=clampi(floori((pos.y+SimBook.EDGE)/(SimBook.EDGE*2)*24),0,23);
		return String.chr(65+col)+str(row+1);
	}

	public Var _init()=>_init(((Var)1877),((Var)false));
	public Var _init(Var key)=>_init(key,((Var)false));
	public Var _init(Var key,Var blank)
	{
		key=toint(key);blank=tobool(blank);
		world_seed=toint(key);
		if(T(blank))return default;
		my_rng.seed=key;
		scatter_rng.seed=key+80137;
		tide_mask.seed=key;
		tide_mask.frequency=0.00088;
		tide_mask.fractal_octaves=2;
		Var used=D();
		Var seeds=A();
		Var coords=A(Vector2i.ZERO,Vec2i(0,1),Vec2i(-1,0),Vec2i(1,0),Vec2i(0,-1),Vec2i(-1,1));
		for(long _ring=1,_ringe=SPAN+1;_ring<_ringe;_ring++){
			Var ring=_ring;
			for(long _z=L(-ring),_ze=L(ring+1);_z<_ze;_z++){
				Var z=_z;
				for(long _x=L(-ring),_xe=L(ring+1);_x<_xe;_x++){
					Var x=_x;
					Var tile=Vec2i(x,z);
					if(maxi(absi(x),absi(z))==ring&&!In(tile,coords))coords.append(tile);
				}
			}
		}
		foreach(Var tile2 in Iter(coords)){
			Var id=islands.size();
			Var ring2=maxi(absi(tile2.x),absi(tile2.y));
			Var spacing=(ring2<3?((Var)288.0):(576.0+(ring2-2)*STEP)/ring2);
			Var p=Vec2(tile2)*spacing+Vec2(my_rng.randf_range(-0.109,0.109),my_rng.randf_range(-0.109,0.109))*spacing;
			Var r=my_rng.randf_range(24,56);
			Var k=my_rng.randi_range(1,5);
			Var phase=my_rng.randf()*TAU;
			Var zone=region(p*SimBook.SCALE_SEA);
			Var landmark=In(tile2,A(Vec2i(-10,-10),Vec2i(0,-10),Vec2i(10,-10),Vec2i(-10,0),Vec2i(3,-3),Vec2i(10,0),Vec2i(-10,10),Vec2i(0,10),Vec2i(10,10)));
			if(ring2>1){
				r=lerpf(33.0,spacing*0.306,pow(my_rng.randf(),1.294));
				if(my_rng.randf()<0.57)k=ZONE_BIAS[zone];
			}
			if(T(landmark)){
				k=ZONE_BIAS[zone];
				r=spacing*0.409;
				landmarks.append(id);
			}
			Var nm="";
			if(id==0){
				p=Vector2.ZERO;
				k=0;
				r=38.0;
				phase=0.2;
			}
			else if(id==1){
				p=Vec2(36,186);
				k=4;
				r=27.0;
			}
			else if(id==2){
				p=Vec2(-237,-48);
				k=1;
				r=32.0;
			}
			else if(id==3){
				p=Vec2(218,74);
				k=0;
				r=35.0;
			}
			else if(id==4){
				p=Vec2(42,-203);
				k=3;
			}
			else if(id==5){
				p=Vec2(-187,226);
				k=2;
			}
			else if(!T(landmark)&&((posmod(tile2.x,4)==1&&posmod(tile2.y,4)==2)||(tile2.x==(-3)&&tile2.y==1)||(tile2.x==3&&tile2.y==(-1))))k=0;
			if(k==0)r=clampf(r,35,94);
			if(T(landmark))r=178.0+scatter_rng.randf()*36.0;
			p=_site(p,r,id,landmark,k==0)*SimBook.SCALE_SEA;
			zone=region(p);
			if(k==0){
				Var j=ports.size();
				nm=(j<PORTS.size()?PORTS[j]:OUTPOST[toint(j/PORTS.size())%8]+SimBook.NAMES[j%SimBook.NAMES.size()]+A(""," Alta"," Nova"," Azul")[toint(j/SimBook.NAMES.size())%4]);
				if(In(nm,used))nm+=" "+square(p);
				r=clampf(r,35,94);
				ports.append(id);
			}
			else{
				if(T(landmark))nm=BIG_NAMES[zone];
				if(id==1)nm="Sichelbucht";
				if(id==2)nm="Tor der Ahnen";
				if(id==4)nm="Schwarze Esse";
				if(id==5)nm="Wilder Garten";
				while(nm==""||In(nm,used)){
					Var front=A("","Klein ","Groß ","Alt ","Neu ")[(id<330?((Var)0):my_rng.randi()%5)];
					nm=front+PREFIX[my_rng.randi()%PREFIX.size()]+SUFFIX[my_rng.randi()%SUFFIX.size()];
				}
			}
			used[nm]=true;
			islands.append(Nil);
			seeds.append(D("id",id,"p",p,"r",r,"r0",r,"r1",former(r,k,landmark),"r2",grown(r,k,landmark),"r3",broad(r,k,landmark),"k",k,"name",nm,"phase",phase,"zone",zone,"landmark",landmark));
		}
		_grow(seeds);
		foreach(Var s in Iter(seeds)){
			Var id2=toint(s.id);
			Var p2=s.p;
			Var r2=tofloat(s.r);
			Var k2=toint(s.k);
			Var phase2=tofloat(s.phase);
			Var zone2=toint(s.zone);
			Var landmark2=tobool(s.landmark);
			Var nm2=s.name_;
			Var island=D("id",id2,"p",p2,"r",r2,"r0",s.r0,"r1",s.r1,"r2",s.r2,"plaza",Vector2.INF,"lots",A(),"quarters",A(),"level",0.0,"homes",A(),"wares",A(),"kind",k2,"name",nm2,"phase",phase2,"risk",clampi(toint(p2.length()/(1180*SimBook.SCALE_SEA))+1+(T(landmark2)?((Var)1):((Var)0)),1,6),"faction",(id2+zone2+2)%3,"region",zone2,"landmark",landmark2,"reach",maxf(r2+37.0,r2*1.35+26.0),"safe",(k2==0?maxf(SimBook.SAFE,r2+46.0):maxf(SimBook.SAFE,r2+33.0)),"shape",(id2<6||k2==0?((Var)0):posmod(id2+world_seed,6)),"ruin_height",0.0,"nodes",A(),"props",A(),"stalls",A(),"huts",A(),"cache",p2+Vector2.UP.rotated(phase2)*r2*0.57,"wreck",p2+Vector2.RIGHT.rotated((k2==0?((Var)(-0.15)):phase2+0.9))*(r2+25.0));
			if(id2==1){
				// Die Einführungsfahrt endet am Strand, nicht im Inneren der gewachsenen Insel.
				// Der Küstenradius hängt vom Weltenschlüssel ab. Platz für den Weg freihalten.
				Var toDock=p2.direction_to(dock(0)+Vec2(5.5,12));
				Var coast=r2*shore(island,atan2(toDock.y,toDock.x),toDock.x*r2,toDock.y*r2);
				island.cache=p2+toDock*maxf(5.0,coast-13.0);
			}
			if(T(landmark2))island.ruin_height=land(island,p2);
			if(k2!=0)_found_village(island);
			Var direction=Vector2.RIGHT.rotated((k2==0?((Var)(-0.15)):phase2+0.9));
			for(long _depth_check=0,_depth_checke=20;_depth_check<_depth_checke;_depth_check++){
				Var depth_check=_depth_check;
				Var clear=true;
				for(long _j2=0,_j2e=8;_j2<_j2e;_j2++){
					Var j2=_j2;
					if(land(island,island.wreck+Vector2.RIGHT.rotated(TAU*j2/8.0)*7.15)>(-3.98))clear=false;
				}
				if(T(clear))break;
				island.wreck+=direction*2.7;
			}
			island.reach=maxf(island.reach,island.wreck.distance_to(p2)+11);
			// Der Werftsteg ragt weiter hinaus als die Küste.
			if(k2==0)island.reach=maxf(island.reach,r2+SLIP_FAR+2.0);
			islands[id2]=island;
			Var cover=maxf(island.reach,island.safe_);
			for(long _y=L(floori((p2.y-cover)/128.0)),_ye=L(floori((p2.y+cover)/128.0)+1);_y<_ye;_y++){
				Var y=_y;
				for(long _x2=L(floori((p2.x-cover)/128.0)),_x2e=L(floori((p2.x+cover)/128.0)+1);_x2<_x2e;_x2++){
					Var x2=_x2;
					Var cell=Vec2i(x2,y);
					if(!T(cells.has(cell)))cells[cell]=A();
					cells[cell].append(id2);
				}
			}
		}
		sites.clear();
		_place_wrecks();
		ensure(0);
		ensure(1);
		return default;
	}

	public Var _place_wrecks()
	{
		// Test all cardinal approaches before the interactive props are generated.
		foreach(Var _a in Iter(islands)){
			Var a=_a;
			for(long _attempt=0,_attempte=24;_attempt<_attempte;_attempt++){
				Var attempt=_attempt;
				Var okay=true;
				for(long _j=0,_je=8;_j<_je;_j++){
					Var j=_j;
					Var pt=a.wreck+Vector2.RIGHT.rotated(TAU*j/8.0)*8.0;
					if(at(pt)!=a.id||land(a,pt)>(-3.1)||maxf(absf(pt.x),absf(pt.y))>SimBook.EDGE-8){
						okay=false;
						break;
					}
				}
				if(T(okay))break;
				a.wreck=a.p+Vector2.RIGHT.rotated(a.phase+attempt*2.39)*(a.r+26.0);
			}
		}
		return default;
	}

	// Dorfplatz am Strand: rund 20 m hinter der Wasserlinie, abseits von Ruinen, Schatz und Kartenversteck.
	public Var _found_village(Var a)
	{
		Var avoid=A(A(a.cache,VILLAGE_FLAT+4.0),A(_hiding_place(a),VILLAGE_FLAT+2.5));
		if(T(a.landmark))avoid.append(A(a.p,62.0));
		else if(In(a.kind,A(1,3,5)))avoid.append(A(a.p,a.r*0.28+VILLAGE_FLAT+1.6));
		if(a.kind==1&&!T(a.landmark))avoid.append(A(a.p+Vec2(-a.r*0.39,-a.r*0.15),VILLAGE_FLAT+2.5));
		if(a.kind==4)avoid.append(A(a.p+Vec2(a.r*0.331,a.r*0.307),VILLAGE_FLAT+5.5));
		if(a.kind==5){
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				avoid.append(A(a.p+Vector2.RIGHT.rotated(a.phase+j*1.3)*a.r*0.54,VILLAGE_FLAT+2.0));
			}
		}
		Var best=-INF;
		Var place=a.p;
		for(long _i=0,_ie=36;_i<_ie;_i++){
			Var i=_i;
			Var az=TAU*i/36.0;
			Var dir=Vector2.RIGHT.rotated(az);
			Var edge=shore(a,az,dir.x,dir.y)*a.r;
			Var beside=11.0/maxf(edge-20.0,10.0);
			Var flank=minf(shore(a,az+beside,dir.x,dir.y),shore(a,az-beside,dir.x,dir.y))*a.r;
			Var spot=a.p+dir*maxf(edge-20.5,0.0);
			Var score=0.35*edge-0.8*maxf(0.0,edge-flank)-1.4*maxf(0.0,flank-edge-3.0)+3.0*fposmod(sin(i*12.9898+a.phase*78.233)*43758.5453,1.0);
			foreach(Var spec in Iter(avoid)){
				Var miss=spec[1]-spot.distance_to(spec[0]);
				if(miss>0.0)score-=6.0+miss*4.0;
			}
			if(score>best){
				best=score;
				place=spot;
			}
		}
		a.level_=clampf(land(a,place),1.8,2.5);
		a.plaza=place;
		return default;
	}

	// Häuser, Feuerstelle und Geräte des Dorfes. SimFolk.cs setzt danach die Bewohner hinein.
	public Var _build_village(Var a,Var reserved)
	{
		Var c=a.plaza;
		Var inland=(c.distance_to(a.p)>1.0?c.direction_to(a.p):Vector2.UP);
		Var wanted=clampi(toint(a.r/14.0),3,6);
		foreach(Var j in Iter(A(0,1,-1,2,-2,3))){
			if(a.homes.size()>=wanted)break;
			Var dir=inland.rotated(j*0.87);
			foreach(Var reach in Iter(A(9.4,10.4,11.6))){
				Var h=c+dir*reach;
				if(land(a,h)<1.05||T(_blocked(a,h,reserved,3.2))||resolve(h,3.0)!=h)continue;
				// Gleiche Drehrichtung wie a.huts: Die Tür zeigt zum Platz.
				a.homes.append(A(h,-atan2(-dir.x,-dir.y),posmod(a.id*5+j*7,12)));
				break;
			}
		}
		foreach(Var home in Iter(a.homes)){
			reserved.append(A(home[0],4.5));
			_obstacle(home[0],2.85);
		}
		reserved.append(A(c,8.4));
		_obstacle(c,0.85);
		// Zwischen den Türen, damit die Wege frei bleiben: [Modell, Ort, Drehung, Größe, Radius].
		Var gear=A(A("Well",0.435,6.1,1.0,0.95),A("Rack",-0.435,6.3,1.0,0.75),A("Cart",1.31,6.4,0.85,0.95),A("Firewood",-1.31,6.2,1.0,0.6),A("Barrel",2.17,6.3,1.0,0.5),A("Garden",-2.6,7.6,1.0,0.0));
		foreach(Var item in Iter(gear)){
			Var dir2=inland.rotated(item[1]);
			Var p=c+dir2*item[2];
			if(land(a,p)<0.9||resolve(p,item[4]+0.2)!=p)continue;
			a.wares.append(A(item[0],p,atan2(-dir2.x,-dir2.y),item[3]));
			if(item[4]>0.0)_obstacle(p,item[4]);
		}
		// Das Boot der Fischer liegt halb auf dem Strand.
		foreach(Var side in Iter(A(0.55,-0.55,0.95,-0.95))){
			Var dir3=((-inland)).rotated(side);
			Var found=false;
			for(long _k=0,_ke=30;_k<_ke;_k++){
				Var k=_k;
				Var p2=c+dir3*(11.0+k*0.6);
				if(land(a,p2)>0.42)continue;
				if(land(a,p2)>0.1&&resolve(p2,1.2)==p2){
					a.wares.append(A("Rowboat",p2,atan2(dir3.x,dir3.y)+0.25,1.0));
					_obstacle(p2,1.1);
					reserved.append(A(p2,2.6));
					found=true;
				}
				break;
			}
			if(T(found))break;
		}
		// Der Pfad zum Strand bleibt frei von Bewuchs.
		for(long _k2=0,_k2e=6;_k2<_k2e;_k2++){
			Var k2=_k2;
			reserved.append(A(c-inland*(9.0+k2*2.4),2.0));
		}
		return default;
	}

	public Var ensure(Var id)
	{
		id=toint(id);
		if(id<0||In(id,loaded))return default;
		if(In(id,drafts))return _adopt(id);
		loaded[id]=true;
		_populate(islands[id]);
		return default;
	}

	// Wahr, sobald die Insel eingerichtet ist. Sonst beginnt die Arbeit daran, ohne das Bild anzuhalten.
	public Var ready(Var id)
	{
		id=toint(id);
		if(id<0||In(id,loaded))return tobool(true);
		if(!T(threaded)){
			ensure(id);
			return tobool(true);
		}
		if(In(id,drafts)){
			if(!T(WorkerThreadPool.is_task_completed(drafts[id].task)))return tobool(false);
			_adopt(id);
			return tobool(true);
		}
		Var maker=get_script().@new(world_seed,true);
		Var copy=islands[id].duplicate(true);
		drafts[id]=D("maker",maker,"island",copy,"task",WorkerThreadPool.add_task(maker._populate_.bind(copy),false,"Island plan "+str(id)));
		return tobool(false);
	}

	public Var _adopt(Var id)
	{
		id=toint(id);
		Var draft=drafts[id];
		WorkerThreadPool.wait_for_task_completion(draft.task);
		drafts.erase(id);
		loaded[id]=true;
		islands[id].merge(draft.island,true);
		foreach(Var cell in Iter(draft.maker.obstacles)){
			if(T(obstacles.has(cell)))obstacles[cell].append_array(draft.maker.obstacles[cell]);
			else {obstacles[cell]=draft.maker.obstacles[cell];}
		}
		return default;
	}

	public override Var _notification(Var what)
	{
		if(what==NOTIFICATION_PREDELETE){
			foreach(Var draft in Iter(drafts.values()))WorkerThreadPool.wait_for_task_completion(draft.task);
			drafts.clear();
		}
		return default;
	}

	public Var _obstacle(Var p,Var r)
	{
		r=tofloat(r);
		for(long _y=L(floori((p.y-r-0.8)/6.0)),_ye=L(floori((p.y+r+0.8)/6.0)+1);_y<_ye;_y++){
			Var y=_y;
			for(long _x=L(floori((p.x-r-0.8)/6.0)),_xe=L(floori((p.x+r+0.8)/6.0)+1);_x<_xe;_x++){
				Var x=_x;
				Var key=Vec2i(x,y);
				if(!T(obstacles.has(key)))obstacles[key]=A();
				obstacles[key].append(Vec3(p.x,p.y,r));
			}
		}
		return default;
	}

	public static Var house_height(Var i)
	{
		i=toint(i);
		return tofloat(3.08+(i%3==0?((Var)2.39):((Var)0.0))+0.4*(i%2));
	}

	// Gasthaus einer Hafenstadt: das erste Haus nahe am Markt (Hausnummern 1, 0, 3, 2, …), vor dessen Tür kein
	// Marktstand steht. hut: Index in a.huts; p und yaw wie das Haus; door: Platz vor der Tür auf der Straßenseite.
	// Leer ohne Hafen.
	public static Var inn(Var a)
	{
		if(a.kind!=0)return D();
		Var fallback=D();
		foreach(Var want in Iter(A(1,0,3,2,5,4,7,6))){
			foreach(Var k in Iter(a.huts.size())){
				Var place=a.huts[k];
				if(place[2]!=want)continue;
				Var yaw=-place[1];
				Var spot=D("hut",k,"index",want,"p",place[0],"yaw",yaw,"door",place[0]+Vec2(sin(yaw),cos(yaw))*3.4);
				if(T(fallback.is_empty()))fallback=spot;
				Var clear=true;
				foreach(Var stall in Iter(a.stalls)){
					if(stall.distance_to(spot.door)<4.8)clear=false;
				}
				if(T(clear))return spot;
			}
		}
		return fallback;
	}

	public static Var flag_point(Var a)
	{
		return a.p+Vec2(0.7,-a.r*0.184+4.4);
	}

	/// Bauplatz eines Bauwerks im Heimatdorf. Die ersten drei stehen am Fahnenmast, die übrigen auf Grundstücken der Stadt.
	public static Var district_site(Var a,Var i)=>district_site(a,i,((Var)0));
	public static Var district_site(Var a,Var i,Var q)
	{
		i=toint(i);
		if(q>0)return a.huts[a["quarters"][q-1][i]][0];
		if(i>2)return a.huts[a["lots"][i-3]][0];
		return a.p+Vec2(A(-4.4,4.4,4.4)[i],-a.r*0.184+A(1.0,1.0,-5.3)[i]);
	}

	/// Drehung wie bei den Häusern: Die Vorderseite zeigt nach (sin, cos).
	public static Var district_yaw(Var a,Var i)=>district_yaw(a,i,((Var)0));
	public static Var district_yaw(Var a,Var i,Var q)
	{
		i=toint(i);
		if(q>0)return -a.huts[a["quarters"][q-1][i]][1];
		if(i>2)return -a.huts[a["lots"][i-3]][1];
		return tofloat(i==0?PI*0.5:-PI*0.5);
	}

	public static Var district_door(Var a,Var i)=>district_door(a,i,((Var)0));
	public static Var district_door(Var a,Var i,Var q)
	{
		Var yaw=district_yaw(a,i,q);
		return district_site(a,i,q)+Vec2(sin(yaw),cos(yaw))*(i>2||q>0?3.7:2.7);
	}

	/// So viele Dörfer haben im Heimathafen nebeneinander Platz. Dorf 0 steht am Fahnenmast.
	public static Var room(Var a)
	{
		return 1+a["quarters"].size();
	}

	/// Mitte eines Dorfs, für Marken und Kompass.
	public static Var quarter_point(Var a,Var q)
	{
		if(q<=0)return flag_point(a);
		Var sum=Vector2.ZERO;
		foreach(Var i in Iter(SimBook.DISTRICTS.size()))sum+=district_site(a,i,q);
		return sum/SimBook.DISTRICTS.size();
	}

	// Grundstücke für die weiteren Bauwerke: die nächsten Häuser am Fahnenmast mit freiem Platz vor der Tür.
	// Lage und Anzahl aller Häuser, Bäume und Fundorte bleiben dabei gleich.
	public Var _choose_lots(Var a)
	{
		Var tavern=inn(a);
		Var flag=flag_point(a);
		Var order=A();
		foreach(Var k in Iter(a.huts.size())){
			if(!T(tavern.is_empty())&&k==tavern["hut"])continue;
			Var place=a.huts[k];
			Var yaw=-place[1];
			Var door=place[0]+Vec2(sin(yaw),cos(yaw))*3.7;
			if(resolve(door,0.6).distance_to(door)>0.05||land(a,place[0])<0.8)continue;
			Var near=false;
			foreach(Var j in Iter(3)){
				if(SimBook.doorstep(a,j).distance_to(place[0])<5.0)near=true;
			}
			if(T(near))continue;
			order.append(A(place[0].distance_to(flag),k));
		}
		order.sort_custom(Lam(_q=>(Var)(Arg(_q,0)[0]<Arg(_q,1)[0])));
		foreach(Var j in Iter(mini(order.size(),SimBook.DISTRICTS.size()-3)))a["lots"].append(order[j][1]);
		_choose_quarters(a,order,flag);
		return default;
	}

	// Dörfer der Mitspieler: je zehn benachbarte Häuser. Dorf 1 liegt dem Fahnenmast am nächsten.
	// Die Häuser bleiben stehen, bis dort jemand baut. Das Ergebnis hängt nur von der Karte ab und ist überall gleich.
	void _choose_quarters(Var a,Var order,Var flag)
	{
		int size=(int)SimBook.DISTRICTS.size().I, first=size-3, count=((int)order.size().I-first)/size, n=count*size;
		if(count<=0)return;
		var x=new double[n];
		var y=new double[n];
		var part=new int[n];
		var free=new System.Collections.Generic.List<int>();
		for(int i=0;i<n;i++){
			Var p=a.huts[order[first+i][1]][0];
			x[i]=p.x.R;
			y[i]=p.y.R;
			free.Add(i);
		}
		double gap(int i,int j)=>(x[i]-x[j])*(x[i]-x[j])+(y[i]-y[j])*(y[i]-y[j]);
		// Erste Aufteilung von außen nach innen. Danach tauschen Dörfer einzelne Häuser, bis alle eng beieinander liegen.
		for(int g=0;g<count;g++){
			int seed=free[free.Count-1];
			free.Sort((i,j)=>gap(i,seed)!=gap(j,seed)?gap(i,seed).CompareTo(gap(j,seed)):i.CompareTo(j));
			for(int k=0;k<size;k++)part[free[k]]=g;
			free.RemoveRange(0,size);
			free.Sort();
		}
		double pull(int i,int g,int without){double sum=0;for(int k=0;k<n;k++)if(part[k]==g&&k!=without)sum+=gap(i,k);return sum;}
		for(int round=0,moved=1;round<40&&moved>0;round++){
			moved=0;
			for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
				if(part[i]==part[j])continue;
				if(pull(i,part[j],j)+pull(j,part[i],i)>=pull(i,part[i],i)+pull(j,part[j],j)-0.01)continue;
				(part[i],part[j])=(part[j],part[i]);
				moved++;
			}
		}
		var far=new double[count];
		var rank=new int[count];
		for(int i=0;i<n;i++)far[part[i]]+=order[first+i][0].R;
		for(int g=0;g<count;g++)rank[g]=g;
		System.Array.Sort(rank,(g,h)=>far[g]!=far[h]?far[g].CompareTo(far[h]):g.CompareTo(h));
		foreach(int g in rank){
			Var huts=A();
			for(int i=0;i<n;i++)if(part[i]==g)huts.append(order[first+i][1]);
			a["quarters"].append(huts);
		}
	}

	public Var _populate(Var a)
	{
		Var rng=(Var)new RandomNumberGenerator();
		rng.seed=world_seed+2347*a.id;
		Var p=a.p;
		Var r=tofloat(a.r);
		Var k=toint(a.kind);
		Var reserved=A(A(a.cache,3.8),A(_hiding_place(a),2.1));
		if(a.id==1){
			Var towardSea=p.direction_to(a.cache);
			for(int n=3;n<=18;n+=3)reserved.append(A(a.cache+towardSea*n,4.5));
		}
		a.ruin_height=land(a,p);
		if(T(a.landmark)){
			reserved.append(A(p,22.0));
			for(long _i=0,_ie=4;_i<_ie;_i++){
				Var i=_i;
				for(long _j=0,_je=5;_j<_je;_j++){
					Var j=_j;
					reserved.append(A(p+Vector2.RIGHT.rotated(PI*i*0.5)*(22+j*4),3.1));
				}
			}
			foreach(Var x in Iter(A(-1,1))){
				foreach(Var z in Iter(A(-1,1)))_obstacle(p+Vec2(x*3.43,z*3.43),0.72);
			}
		}
		else if(k==1){
			Var st=p+Vec2(-r*0.39,-r*0.15);
			_obstacle(st,1.72);
			reserved.append(A(st,2.4));
		}
		else if(k==4){
			foreach(Var side in Iter(A(-1,1))){
				_obstacle(a.cache+Vec2(side*2.1,1.35),0.52);
				Var arch=p+Vec2(r*0.331+side*4.311,r*0.307);
				_obstacle(arch,0.887);
				reserved.append(A(arch,1.25));
			}
		}
		if(k==0){
			Var positions=A(Vec2(0.7,-r*0.184),Vec2(-6.97,r*0.83),Vec2(7.43,r*0.832));
			foreach(Var s in Iter(A(-1,1))){
				positions.append(Vec2(r*0.36*s,-r*0.46));
				positions.append(Vec2(s*4.05,r*0.788));
			}
			foreach(Var i2 in Iter(positions.size())){
				Var loc=p+positions[i2];
				Var radius=A(2.5,1.271,0.927,2.67,1.02,2.67,1.02)[i2];
				_obstacle(loc,radius);
				reserved.append(A(loc,radius+0.55));
			}
			for(long _i3=0,_i3e=4;_i3<_i3e;_i3++){
				Var i3=_i3;
				Var spot=p+Vec2(A(-4.5,4.5,-4.6,4.6)[i3],r*0.65-6.0*toint(i3/2.0));
				a.stalls.append(spot);
				reserved.append(A(spot,3.5));
				foreach(Var end in Iter(A(-1.2,1.2)))_obstacle(spot+Vec2(signf(spot.x-p.x)*1.0,end),1.25);
			}
			_obstacle(p+Vec2(-5.1,r*0.3),0.95);
			_obstacle(p+Vec2(-3.7,r*0.71),0.95);
			for(long _i4=0,_i4e=13;_i4<_i4e;_i4++){
				Var i4=_i4;
				Var side2=(i4%2==0?((Var)(-1)):((Var)1));
				Var h=p+Vec2(side2*(8.9+(i4%4)*1.3),r*0.43-7*toint(i4/2.0));
				if(i4>=8)h=p+Vec2(side2*(18+(i4%3)*1.3),r*0.25-9*toint((i4-8)/2.0));
				if(i4==12)h=p+Vec2(-2,-r*0.4);
				if(land(a,h)<0.7)continue;
				a.huts.append(A(h,side2*PI*0.5+rng.randf_range(-0.23,0.23),i4));
				reserved.append(A(h,4.7));
				_obstacle(h,2.85);
			}
			// Fässer am Bohlensteg des Gasthauses (ArtInn.cs) sind fest.
			Var tavern=inn(a);
			if(!T(tavern.is_empty())){
				foreach(Var side3 in Iter(A(-1.0,1.0)))_obstacle(tavern.p+Vec2(side3*2.35,2.9).rotated(-tavern.yaw),0.42);
			}
			a.beacon=p+Vec2(-r*0.64,r*0.31);
			reserved.append(A(a.beacon,4.5));
			_obstacle(a.beacon,2.6);
			for(long _j2=0,_j2e=9;_j2<_j2e;_j2++){
				Var j2=_j2;
				reserved.append(A(p+yard_axis()*(r-9.0+j2*2.4),2.6));
			}
			if(a.id==0)SimStaff.fence(this,a,reserved);
		}
		else if(In(k,A(1,3,5))){
			for(long _i5=0,_i5e=7;_i5<_i5e;_i5++){
				Var i5=_i5;
				Var spot2=p+Vector2.UP.rotated(TAU*i5/8.0)*r*0.28;
				// Auf den neun großen Inseln steht hier nichts. Der Platz bleibt trotzdem frei.
				if(!T(a.landmark))_obstacle(spot2,0.85);
				reserved.append(A(spot2,1.3));
			}
			if(!T(a.landmark)){
				if(k==3){
					for(long _j3=0,_j3e=20;_j3<_j3e;_j3++){
						Var j3=_j3;
						_obstacle(p+Vector2.RIGHT.rotated(j3*TAU/20.0)*r*0.147,1.0);
					}
				}
				else{
					_obstacle(p,2.9);
					reserved.append(A(p,3.6));
				}
				if(k==5){
					for(long _j4=0,_j4e=3;_j4<_j4e;_j4++){
						Var j4=_j4;
						Var tower=p+Vector2.RIGHT.rotated(a.phase+j4*1.3)*r*0.54;
						_obstacle(tower,1.6);
						reserved.append(A(tower,2.2));
					}
				}
			}
		}
		if(k!=0)_build_village(a,reserved);
		SimPlaces.Lay(this,a,reserved);
		if(k==0){
			// Extend the town on the existing island. Docks and shore coordinates stay valid in old saves.
			reserved.append(A(flag_point(a),3.7));
			if(a.id==0){
				for(long _i6=0,_i6e=3;_i6<_i6e;_i6++){
					Var i6=_i6;
					reserved.append(A(district_site(a,i6),2.35));
					_obstacle(district_site(a,i6),1.59);
				}
			}
			_obstacle(flag_point(a),0.51);
			Var lanes=A();
			for(long _z2=-10,_z2e=10;_z2<_z2e;_z2++){
				Var z2=_z2;
				for(long _x2=-10,_x2e=11;_x2<_x2e;_x2++){
					Var x2=_x2;
					Var offset=Vec2(x2*7.65,z2*7.6+1.5);
					if(absf(offset.x)<6.0||offset.length()>r*0.91)continue;
					lanes.append(offset);
				}
			}
			lanes.sort_custom(Lam(_q48=>{Var l=Arg(_q48,0);Var h2=Arg(_q48,1);return (Var)(l.length_squared()<h2.length_squared());}));
			// Second staggered row fills shore lots on the smallest islands.
			foreach(Var offset2 in Iter(lanes.duplicate())){
				Var shifted=offset2+Vec2(3.82,3.8);
				if(absf(shifted.x)>5.9&&shifted.length()<r*0.93)lanes.append(shifted);
			}
			foreach(Var offset3 in Iter(lanes)){
				if(a.huts.size()>=clampi(toint(r*0.94),33,72))break;
				Var h3=p+offset3;
				if(land(a,h3)<0.88||T(_blocked(a,h3,reserved,2.52)))continue;
				a.huts.append(A(h3,signf(offset3.x)*PI*0.5+sin(offset3.y)*0.055,a.huts.size()+13));
				reserved.append(A(h3,4.35));
				_obstacle(h3,2.91);
			}
		}
		Var node_count=(k==0?((Var)8):clampi(toint(r*0.27),13,60));
		foreach(Var i7 in Iter(node_count)){
			for(long _attempt=0,_attempte=26;_attempt<_attempte;_attempt++){
				Var attempt=_attempt;
				Var rad=r*rng.randf_range(0.48,0.87);
				Var pos=p+Vector2.UP.rotated(rng.randf()*TAU)*rad;
				if(land(a,pos)<0.25||T(_blocked(a,pos,reserved,1.1)))continue;
				a.nodes_.append(A(i7%4,pos));
				if(i7%4==3)_obstacle(pos,0.28);
				reserved.append(A(pos,1.1));
				break;
			}
		}
		a.nodes_.append(A(5,a.wreck));
		for(long _i8=0,_i8e=4;_i8<_i8e;_i8++){
			Var i8=_i8;
			a.nodes_.append(A(4,a.wreck+Vector2.UP.rotated(i8*1.6)*rng.randf_range(3.0,7.0)));
		}
		if(k!=0)a.nodes_.append(A(6,a.cache));
		// Use an independent deterministic placement sequence for extra chests.
		Var extras=(k==0?((Var)1):clampi(toint(r/34.0),1,5));
		for(long _j5=0,_j5e=128;_j5<_j5e;_j5++){
			Var j5=_j5;
			if(extras==0)break;
			Var point=p+Vector2.RIGHT.rotated(a.phase+j5*2.39996)*r*(0.46+0.38*fposmod(j5*0.61803,1.0));
			if(land(a,point)<0.57||T(_blocked(a,point,reserved,1.6))||resolve(point,0.9)!=point)continue;
			a.nodes_.append(A(6,point));
			reserved.append(A(point,2.4));
			extras-=1;
		}
		if(In(k,A(2,5))&&!T(a.landmark)){
			// A relatively flat, clear landing for two sentries and a raidable stash.
			for(long _j6=0,_j6e=128;_j6<_j6e;_j6++){
				Var j6=_j6;
				Var spot3=p+Vector2.RIGHT.rotated(a.phase+j6*2.39996)*r*(0.46+0.25*fposmod(j6*0.61803,1.0));
				if(T(_blocked(a,spot3,reserved,3.8))||resolve(spot3,3.0)!=spot3)continue;
				Var y=land(a,spot3);
				if(y<1.1)continue;
				Var clear=true;
				foreach(Var dx in Iter(A(-2.7,0.0,2.7))){
					foreach(Var dz in Iter(A(-1.4,1.4))){
						Var level=land(a,spot3+Vec2(dx,dz));
						if(level<0.45||absf(level-y)>1.21)clear=false;
					}
				}
				if(!T(clear))continue;
				a.camp=spot3;
				a.stash=a.nodes_.size();
				a.nodes_.append(A(7,spot3));
				reserved.append(A(spot3,4.5));
				foreach(Var side4 in Iter(A(-1,1)))_obstacle(spot3+Vec2(side4*1.67,-1.27),0.31);
				break;
			}
		}
		// Die Pflanzen fragen sehr oft nach freiem Platz. Ein Raster ersetzt die Suche in der ganzen Liste.
		Var taken=D();
		foreach(Var zone in Iter(reserved)){
			Var span=zone[1]+0.45;
			for(long _y2=L(floori((zone[0].y-span)/8.0)),_y2e=L(floori((zone[0].y+span)/8.0)+1);_y2<_y2e;_y2++){
				Var y2=_y2;
				for(long _x3=L(floori((zone[0].x-span)/8.0)),_x3e=L(floori((zone[0].x+span)/8.0)+1);_x3<_x3e;_x3++){
					Var x3=_x3;
					Var cell=Vec2i(x3,y2);
					if(!T(taken.has(cell)))taken[cell]=A();
					taken[cell].append(zone);
				}
			}
		}
		Var density=(k==2?((Var)4.5):(k==0?((Var)3.4):((Var)2.45)))*(1.0+clampf((r-55.0)/110.0,0.0,1.1));
		foreach(Var i9 in Iter(toint(r*density))){
			Var pos2=p+Vector2.UP.rotated(rng.randf()*TAU)*r*sqrt(rng.randf())*1.04;
			Var h4=land(a,pos2);
			if(h4<(-0.35)||T(_blocked(a,pos2,taken.get(Vec2i(((pos2/8.0)).floor()),A()),0.45)))continue;
			Var t=rng.randi_range(0,9);
			Var kind=(t<4?((Var)0):(t<7?((Var)1):((Var)2)));
			if(k==3&&t<7)kind=1;
			if(k==5&&t<5)kind=1;
			if(h4<0.24)kind=1;
			Var s2=rng.randf_range(0.62,1.44);
			if(kind==0||kind==1){
				if(resolve(pos2,0.77)!=pos2)continue;
				_obstacle(pos2,(kind==0?0.25*s2:0.63*s2));
			}
			a.props.append(A(kind,pos2,s2,rng.randf()*TAU));
		}
		Var high=k==3||k==5||In(a.region_,A(0,2,5,6,8));
		Var trials=(k!=0?toint(r*0.68):((Var)14));
		foreach(Var i10 in Iter(trials)){
			Var rad2=r*rng.randf_range(0.253,0.896);
			Var pos3=p+Vector2.UP.rotated(rng.randf()*TAU)*rad2;
			if(k==0&&pos3.y>p.y+4)continue;
			Var y3=land(a,pos3);
			if(y3<0.44)continue;
			Var s3=rng.randf_range(0.94,(T(high)?((Var)3.8):((Var)1.94)));
			if(T(_blocked(a,pos3,reserved,s3+1.6))||resolve(pos3,0.85)!=pos3)continue;
			_obstacle(pos3,s3*0.89);
			reserved.append(A(pos3,s3));
			a.props.append(A(3,pos3,s3,rng.randf()*TAU));
		}
		if(k==0){
			foreach(Var v in Iter(A(Vec2(-0.49,0.57),Vec2(-0.68,0.531),Vec2(0.36,0.787),Vec2(0.589,0.57),Vec2(-0.767,0.11),Vec2(0.71,0.32)))){
				Var spot4=p+v*r;
				// Im Werfthafen steht keine Palme im Weg.
				if(a.id==0&&spot4.distance_to(SimStaff.at(a,-12.0,0.0))<20.0)continue;
				if(land(a,spot4)>0.26&&resolve(spot4,0.51)==spot4){
					_obstacle(spot4,0.35);
					a.props.append(A(0,spot4,rng.randf_range(1.11,1.49),rng.randf()*TAU));
				}
			}
			// Strandgut für den ersten Bootsbau: Treibholz und Fasern nahe dem Steg.
			Var kinds=A(0,2,0,0,2,0);
			Var placed=0;
			foreach(Var ring in Iter(A(0.74,0.68,0.8,0.62,0.86,0.56))){
				foreach(Var dx2 in Iter(A(-11.0,11.0,-15.5,15.5,-20.0,20.0,-25.0,25.0))){
					if(placed>=kinds.size())break;
					Var pos4=p+Vec2(dx2,r*ring);
					Var h5=land(a,pos4);
					if(h5<0.12||h5>2.4||T(_blocked(a,pos4,reserved,1.0))||resolve(pos4,0.45)!=pos4)continue;
					a.nodes_.append(A(kinds[placed],pos4));
					reserved.append(A(pos4,2.2));
					placed+=1;
				}
			}
		}
		if(a.id==0)_choose_lots(a);
		SimFolk.settle(Me,a);
		return default;
	}

	public Var _blocked(Var a,Var pos,Var zones,Var extra)
	{
		extra=tofloat(extra);
		if(a.kind==0&&absf(pos.x-a.p.x)<7&&pos.y>a.p.y-a.r*0.45)return tobool(true);
		foreach(Var zone in Iter(zones)){
			if(pos.distance_squared_to(zone[0])<pow(zone[1]+extra,2))return tobool(true);
		}
		return tobool(false);
	}

	public static Var shore(Var a,Var az,Var rel_x,Var rel_y)
	{
		az=tofloat(az);rel_x=tofloat(rel_x);rel_y=tofloat(rel_y);
		Var phase=tofloat(a.phase);
		Var f=sin(az*3.0+phase)*0.094+cos(az*5.0-phase)*0.059+sin(az*10.0+phase*1.7)*0.029;
		if(a.kind==0){
			if(rel_y>0)f*=smoothstep(5.0,14.0,absf(rel_x));
			return tofloat(1.0+f);
		}
		if(a.kind==4)f+=sin(az*2.0+phase)*0.124;
		Var t=az+phase;
		{
			Var t1_=a.shape_;
			if(t1_==1)f=0.6*f+cos(t*2.0)*0.247-0.045;
			else if(t1_==2)f=0.74*f+cos(t*4.0+0.9)*0.139+sin(t)*0.086;
			else if(t1_==3)f=0.81*f+sin(t*3.0)*0.123-0.26*pow(maxf(0,cos(t)),7);
			else if(t1_==4)f=0.61*f+sin(t*2.0)*0.198+sin(t*7.0)*0.095;
			else if(t1_==5)f=0.75*f+0.218*cos(t)-0.07*cos(t*6.0);
		}
		return tofloat(clampf(1.0+f,0.666,1.284));
	}

	public static Var land(Var a,Var pos)
	{
		Var rel=pos-a.p;
		Var radius=tofloat(a.r);
		Var v=tofloat(rel.length()/radius);
		if(v>1.46)return tofloat(-6.0);
		Var az=atan2(rel.y,rel.x);
		Var phase=tofloat(a.phase);
		Var d=(shore(a,az,rel.x,rel.y)-v)*radius;
		Var hill=clampf((d-5.0)/(radius*0.72),0,1);
		Var height=clampf(d*0.245,-6.0,1.65);
		if(d<0)height=maxf(-6.0,0.44*d);
		if(hill>0){
			Var rugged=0.24*sin(rel.x*0.44+phase)+0.3*cos(rel.y*0.32-phase)+0.14*sin(rel.x*0.74+rel.y*0.9);
			Var peak=A(3.8,5.0,6.8,13.8,2.7,10.5)[a.kind];
			if(radius>55&&a.kind!=0){
				Var lift=clampf((radius-55.0)*0.205,0.0,26.0);
				peak+=lift*(a.kind==4?((Var)0.39):((Var)1.18));
				rugged+=clampf(lift*0.065,0,1.42)*(sin(rel.x*0.08+phase)*cos(rel.y*0.09)+0.48*sin(rel.y*0.17));
			}
			Var strength=hill*hill*(3-2*hill);
			height+=strength*(peak+rugged*2.5)+rugged*hill;
			if(a.kind==3&&v<0.21)height-=smoothstep(0.21,0.03,v)*3.6;
			if(a.kind==0){
				// A continuous rising road links the quay to the watchtower.
				Var street=1.0-smoothstep(4.0,20.0,absf(rel.x));
				Var rise=smoothstep(-radius*0.32,radius*0.14,rel.y);
				height=lerpf(height,minf(2.05,height),street*rise);
			}
			if(T(a.landmark)&&a.ruin_height>0&&rel.length_squared()<2025.0){
				Var dist=rel.length();
				Var apron=a.ruin_height-2.21*smoothstep(2.0,16.0,dist);
				height=lerpf(apron,height,smoothstep(21.0,45.0,dist));
			}
		}
		// Vor der Werft ist das Becken ausgebaggert, auch wo die Küste ausbuchtet.
		if(a.kind==0&&height>(-1.6)&&rel.x>radius*0.7){
			Var axis=yard_axis();
			Var gap=maxf(SLIP_NEAR-rel.dot(axis)+radius,absf(rel.dot(axis.orthogonal()))-YARD_HALF-SLIP_WIDE);
			if(gap<3.0)height=minf(height,lerpf(-1.6,height,smoothstep(0.0,3.0,gap)));
		}
		// Ebener Dorfplatz auf den Inseln ohne Hafen.
		Var plaza=pos-a.plaza;
		if(absf(plaza.x)<VILLAGE_EDGE&&absf(plaza.y)<VILLAGE_EDGE){
			Var away=plaza.length();
			if(away<VILLAGE_EDGE)height=lerpf(a.level_,height,smoothstep(VILLAGE_FLAT,VILLAGE_EDGE,away));
		}
		return tofloat(height);
	}

	public Var at(Var pos)
	{
		Var cell=Vec2i(((pos/128.0)).floor());
		if(!T(cells.has(cell)))return toint(-1);
		Var closest=-1;
		Var dist=INF;
		foreach(Var i in Iter(cells[cell])){
			Var a=islands[i];
			Var ds=pos.distance_squared_to(a.p);
			if(ds<a.reach*a.reach&&sqrt(ds)-a.r<dist){
				dist=sqrt(ds)-a.r;
				closest=i;
			}
		}
		return toint(closest);
	}

	public Var floor_y(Var pos)
	{
		Var id=at(pos);
		if(id==(-1))return tofloat(-6.0);
		return tofloat(land(islands[id],pos));
	}

	// Common lookup for the contract map and the encounter spawner.
	public Var patrol_point(Var id)
	{
		id=toint(id);
		Var a=islands[id];
		if(id==0)return a.p+Vec2(0.5087,0.8609)*(a.r+52.0);
		if(id==1)return a.p+Vec2(0.7071,-0.7071)*(a.r+72.0);
		return a.p+Vector2.RIGHT.rotated(a.phase)*(a.r+65);
	}

	public Var patrol_kind(Var id)
	{
		id=toint(id);
		if(id==0||id%6==0||islands[id].kind==0)return toint(2);
		if(id%11==0)return toint(6);
		if(id%13==0)return toint(3);
		return toint(1);
	}

	// Tempelinseln mit Platz für einen Steinkoloss. Insel 2 liegt nah am Start.
	public Var colossus(Var id)
	{
		id=toint(id);
		if(id<0||id>=islands.size())return tobool(false);
		Var a=islands[id];
		return tobool(a.kind==1&&(id==2||(a.r>=45&&id%3==1)));
	}

	public Var ground(Var pos)=>ground(pos,((Var)false));
	public Var ground(Var pos,Var submerged)
	{
		submerged=tobool(submerged);
		Var id=at(pos);
		if(id==(-1))return tofloat(-6.0);
		Var a=islands[id];
		Var h=land(a,pos);
		if(T(a.landmark)){
			Var v=((pos-a.p)).abs();
			Var reach=maxf(v.x,v.y);
			if(reach<=15.5){
				Var steps=clampi(floori((15.5-reach)/1.485),0,7);
				h=maxf(h,a.ruin_height-0.425+steps*1.49);
			}
			if(minf(v.x,v.y)<2.13&&reach<18.3){
				Var stairs=clampi(roundi((18.0-reach)/0.493),0,25);
				h=maxf(h,a.ruin_height-2.108+stairs*0.475);
			}
		}
		if(!T(submerged)&&T(pier(a,pos)))return tofloat(maxf(h,SimBook.PIERY));
		return tofloat(h);
	}

	public static Var pier(Var a,Var pos)=>pier(a,pos,((Var)0.0));
	public static Var pier(Var a,Var pos,Var margin)
	{
		margin=tofloat(margin);
		if(a.kind!=0)return tobool(false);
		Var rel=pos-a.p;
		if(rel.y>=a.r*0.71-margin&&rel.y<=a.r+15.0+margin&&absf(rel.x)<=1.85+margin)return tobool(true);
		return tobool(yard_pier(a,pos,margin));
	}

	public static Var yard_axis()
	{
		return Vec2(cos(YARD_ANGLE),sin(YARD_ANGLE));
	}

	public static Var yard_pier(Var a,Var pos)=>yard_pier(a,pos,((Var)0.0));
	public static Var yard_pier(Var a,Var pos,Var margin)
	{
		margin=tofloat(margin);
		if(a.kind!=0)return tobool(false);
		Var rel=pos-a.p;
		Var d=yard_axis();
		Var along=rel.dot(d);
		return tobool(along>=a.r-3.0-margin&&along<=a.r+43.0+margin&&absf(rel.dot(d.orthogonal()))<=YARD_HALF+margin);
	}

	public static Var slip(Var a,Var pos)=>slip(a,pos,((Var)0.0));
	public static Var slip(Var a,Var pos,Var margin)
	{
		margin=tofloat(margin);
		if(a.kind!=0)return tobool(false);
		Var rel=pos-a.p;
		Var d=yard_axis();
		Var along=rel.dot(d);
		return tobool(along>=a.r+SLIP_NEAR-margin&&along<=a.r+SLIP_FAR+margin&&absf(rel.dot(d.orthogonal()))<=YARD_HALF+SLIP_WIDE+margin);
	}

	// Liegeplatz eines frisch vom Stapel gelaufenen Schiffs: vor dem Ende des Werftstegs.
	public static Var launch(Var a,Var hull)
	{
		hull=toint(hull);
		return a.p+yard_axis()*(a.r+SLIP_FAR+SimBook.LENGTH[hull]*0.5+3.5);
	}

	// Mitte eines Rohbaus. Das Floß reicht 0,78 Schiffslängen nach vorn und hinten.
	public static Var berth(Var a,Var slot,Var hull)
	{
		slot=toint(slot);hull=toint(hull);
		Var d=yard_axis();
		Var side=(slot==0?((Var)(-1.0)):((Var)1.0));
		return a.p+d*(a.r+4.5+SimBook.LENGTH[hull]*0.78)+d.orthogonal()*side*(YARD_HALF+0.4+SimBook.WIDTH[hull]*0.5+0.45);
	}

	public static Var berth_yaw()
	{
		return tofloat(SimBook.heading(yard_axis()));
	}

	// Abstand eines Punkts zum Floß auf einer Helling.
	public static Var berth_gap(Var a,Var slot,Var hull,Var pos)
	{
		slot=toint(slot);hull=toint(hull);
		Var d=yard_axis();
		Var rel=pos-berth(a,slot,hull);
		Var along=maxf(0.0,absf(rel.dot(d))-SimBook.LENGTH[hull]*0.78);
		Var across=maxf(0.0,absf(rel.dot(d.orthogonal()))-(SimBook.WIDTH[hull]*0.5+0.45));
		return tofloat(Vec2(along,across).length());
	}

	public Var resolve(Var pos)=>resolve(pos,((Var)0.37));
	public Var resolve(Var pos,Var radius)
	{
		radius=tofloat(radius);
		Var key=Vec2i(((pos/6.0)).floor());
		if(T(obstacles.has(key))){
			foreach(Var o in Iter(obstacles[key])){
				Var v=pos-Vec2(o.x,o.y);
				Var dist=v.length();
				if(dist<o.z+radius)pos+=v/maxf(dist,0.0001)*(o.z+radius-dist);
			}
		}
		return pos.clamp(Vector2.ONE*(-SimBook.EDGE),Vector2.ONE*SimBook.EDGE);
	}

	public Var dock(Var id)
	{
		id=toint(id);
		Var a=islands[id];
		return a.p+Vec2(0,a.r+8.0);
	}

	public Var spawn(Var id)
	{
		id=toint(id);
		Var a=islands[id];
		return a.p+Vec2(0,a.r+3.0);
	}

	public Var nearest_port(Var pos)=>nearest_port(pos,((Var)(-1)));
	public Var nearest_port(Var pos,Var except)
	{
		except=toint(except);
		Var nearest=-1;
		Var best=INF;
		foreach(Var id in Iter(ports)){
			Var q=pos.distance_squared_to(islands[id].p);
			if(except!=id&&q<best){
				best=q;
				nearest=id;
			}
		}
		return toint(nearest);
	}

	public Var port_at(Var pos)
	{
		Var id=at(pos);
		if(id>=0&&islands[id].kind==0&&pos.distance_to(islands[id].p)<=islands[id].safe_)return toint(id);
		return toint(-1);
	}

	public Var safe(Var pos)
	{
		Var cell=Vec2i(((pos/128.0)).floor());
		if(!T(cells.has(cell)))return tobool(false);
		foreach(Var i in Iter(cells[cell])){
			if(islands[i].kind==0&&pos.distance_squared_to(islands[i].p)<islands[i].safe_*islands[i].safe_)return tobool(true);
		}
		return tobool(false);
	}

	public Var near_islands(Var pos,Var radius)
	{
		radius=tofloat(radius);
		Var result=A();
		foreach(Var a in Iter(islands)){
			if(pos.distance_squared_to(a.p)<radius*radius)result.append(a.id);
		}
		return result;
	}

	public Var marker(Var id)
	{
		id=toint(id);
		return _hiding_place(islands[id]);
	}

	public static Var _hiding_place(Var a)
	{
		return a.p+Vector2.RIGHT.rotated(a.phase-0.72)*a.r*0.39;
	}

	public Var location(Var pos)
	{
		Var id=at(pos);
		if(id!=(-1))return islands[id].name_;
		return REGIONS[region(pos)]+" · "+square(pos);
	}
}
}
