#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldActors : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var OMEN_COLORS=A(Col("ff7a3d"),Col("ff4f5e"),Col("c264ff"),Col("5ff2e0"));
	public static readonly Var OMEN_TIME=A(1.35,1.5,2.6,9.0);
	// Netz (Client): Snapshots kommen mit 20 Hz und schwankender Laufzeit. Fremde Figuren stehen zwischen zwei
	// empfangenen Lagen, NET_DELAY hinter der geschätzten Serverzeit: gleichmäßige Bewegung statt Nachziehen mit
	// Tempo-Sägezahn. Eigene Figur, Schiffe (vorhergesagt) und NPCs (Server bewegt sie nur mit 15 Hz) ziehen weiter nach.
	public const double NET_DELAY=0.1;
	public const double SERVER_HZ=60.0;
	public static readonly Var ROPE=Col(0.42,0.31,0.19);
	// Enterkampf: Matrosen an Deck des geenterten Schiffs. Posten aus B.hand_spot, Leben und Ausholen aus dem
	// Snapshot (Bits: 0-3 leben, 4-5 wer ausholt, 6 holt aus, 7 Flagge gestrichen). Gefallene sinken an Deck zusammen.
	public static readonly Var HAND_LOOKS=A(A(2,2,1,2,1,5,1,0),A(4,0,0,3,5,1,2,2),A(1,1,2,0,1,3,0,1),A(3,0,1,1,5,1,0,0));
	public Var sailors=D();
	public Var docks=D();
	public Var ships=D();
	public Var tide=0.0;
	public Var rough=0.0;
	public Var enemies=D();
	public Var escorts=D();
	public Var balls=D();
	public Var vendors=D();
	// Dorfbewohner und Leute auf der Straße (WorldVillagers.cs).
	public Var people;
	// Schankraum (WorldInterior.cs), sobald die Bühne ihn hat.
	public Var room;
	Var townsfolk_v;
	public Var townsfolk
	{
		get
		{
			return people.nodes();
		}
		set{townsfolk_v=value;}
	}
	public Var neighbors=A();
	public Var vendor_port=-1;
	public Var flock=A();
	public Var school=A();
	public Var extras=D();
	public Var studio;
	public Var world;
	public Var grade=2;
	public Var runtime=0.0;
	public Var frame=0;
	public Var bird_center;
	public Var mat_outline=(Var)new ShaderMaterial();
	public Var moonlit=false;
	public Var budget=2;
	public Var spawn_delay=0.0;
	public Var occluders=D();
	public Var title=false;
	public Var active_event=-1;
	public Var flotsam;
	public Var secret;
	public Var merchant_clock=0.0;
	public Var sparse=false;
	public Var omens=A();
	// Einzelspieler/Host: Die Simulation läuft in festen 60-Hz-Schritten, gezeichnet wird öfter. Schiffe und Figuren
	// liegen zwischen der vorletzten und der letzten Lage (Bruchteil des laufenden Physikschritts): gleichmäßige Bewegung
	// mit einem Schritt (16,7 ms) Verzögerung statt Nachziehen mit Restruckeln. Im Netz (20 Hz) bleibt das Nachziehen.
	public Var tick_age=-1.0;
	public Var tick_seen=0.0;
	double tick_span=1;
	public Var tick_f=1.0;
	public Var fresh=false;
	public Var net_offset=0.0;
	public Var net_target=0.0;
	public Var net_synced=false;
	public Var net_stamp=0.0;
	public Var net_time=0.0;
	// Enterleinen: Beim Entern spannen drei Taue mit Haken von der Reling des nächsten Spielerschiffs zur Reling des
	// Gegners. Wer hinüberschwingt, hängt an einem Tau vom Großmast. Gekapert: weiße Flagge beim Kapitän.
	public Var rope_mesh;
	public Var ego=false;
	// Die Außenkamera steht so dicht an der eigenen Figur, dass sie das Bild füllen würde.
	public Var hide_me=false;
	// Blickrichtung der Ego-Kamera: Der eigene Körper dreht sich mit, damit Arme und Waffe im Bild bleiben.
	public Var ego_yaw=0.0;
	// Schwenk der bemannten Batterien je Schiff: x Backbord, y Steuerbord.
	public Var swivels=D();

	public WorldActors()
	{
		people=(Var)WorldVillagers.New();
		townsfolk_v=A();
		bird_center=Vector3.ZERO;
	}
	public static WorldActors New()=>new WorldActors();

	public Var setup(Var art,Var chart)=>setup(art,chart,((Var)2),((Var)false));
	public Var setup(Var art,Var chart,Var q)=>setup(art,chart,q,((Var)false));
	public Var setup(Var art,Var chart,Var q,Var menu)
	{
		q=toint(q);menu=tobool(menu);
		studio=art;
		world=chart;
		title=menu;
		grade=q;
		name="Cast";
		mat_outline.shader=load("res://shaders/outline.shader");
		add_child(people);
		people.setup(studio,world,grade);
		Var gull=ArtFauna.gull(studio);
		foreach(Var i in Iter((T(menu)?((Var)9):((Var)6)))){
			Var g=ArtForge.render(Me,gull,"Seagull",false);
			g.scale_=Vector3.ONE*(0.62+0.077*(i%4));
			g.visible=false;
			flock.append(g);
		}
		Var fish=ArtGarden.mesh_for("fish",0).mesh(studio.wood);
		for(long _i2=0,_i2e=12;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var g2=ArtForge.render(Me,fish,"Damselfish",false);
			g2.layers=4;
			g2.visible=false;
			school.append(g2);
		}
		return default;
	}

	// Mund eines angeheuerten Crewmitglieds, sonst die Mitte des Decks.
	public Var crew_mouth(Var ship,Var k)
	{
		if(!T(ships.has(ship)))return Vector3.ZERO;
		Var item=ships[ship];
		if(k>=0&&T(item.has("crew"))&&k<item.crew_.size())return item.crew_[k].global_position+Vec3(0,1.55,0);
		return item.node_.global_position+Vec3(0,SimBook.DECK+1.5,0);
	}

	// Mundhöhe eines Gesprächspartners in der Welt (Nummern wie in SimFolk.cs).
	public Var mouth_of(Var i)
	{
		i=toint(i);
		if(i>=SimFolk.GUEST&&i<1000)return (T(room)&&T(room.live)?room.mouth_of(i):Vector3.INF);
		Var node=Nil;
		Var size=1.0;
		// Auch die Leute im Werfthafen (ab 300) und die der Mitspieler (ab 1000) stehen in cast.
		if(T(people.cast.has(i))){
			node=people.cast[i].node_;
			size=(people.cast[i].person_).size_;
			if(people.cast[i].act==12)size*=0.72;
		}
		else if(i>=200)node=(T(vendors.has(i-200))?vendors[i-200].node_:Nil);
		else if(i>=100)node=(i-100<neighbors.size()?neighbors[i-100]:Nil);
		return (T(node)?node.global_position+Vec3(0,1.55*size,0):Vector3.INF);
	}

	public Var _create_sailor(Var id,Var info,Var local,Var low)
	{
		id=toint(id);local=tobool(local);low=tobool(low);
		Var actor=(Var)ArtSailor.New();
		add_child(actor);
		actor.setup(studio,info.look_,info.gear,(T(low)?((Var)1):((Var)0)));
		if(T(local)){{Var t1_=actor.mesh_instance;t1_.material_overlay=mat_outline;}}
		return D("node",actor,"low",low,"def",hash(A(info.look_,info.gear)),"new",true,"id",id,"pos",Vector3.ZERO,"last",0.0);
	}

	public Var _ship(Var id,Var kind,Var style,Var lod)=>_ship(id,kind,style,lod,((Var)SimBook.BUILT));
	public Var _ship(Var id,Var kind,Var style,Var lod,Var progress)
	{
		id=toint(id);kind=toint(kind);lod=toint(lod);progress=toint(progress);
		Var obj=studio.ship(Me,kind,style,lod,progress);
		return D("node",obj,"def",hash(A(kind,style,progress)),"lod",lod,"new",true,"id",id,"pos",Vector3.ZERO,"deck",false,"build",progress);
	}

	// Eigenes Schiff: Umbauten der Werft und Geschenke der Geschichte sind am Rumpf zu sehen.
	void _refit(Var item,Var data,Var parts,Var lod)
	{
		Var key=hash(A(parts,data.hull_,data.style,lod<2));
		if(T(item.has("refit"))&&item["refit"]==key)return;
		item["refit"]=key;
		if(T(item.has("gear"))&&item["gear"]!=Nil)item["gear"].queue_free();
		item["gear"]=Nil;
		item["streamers"]=Nil;
		if(lod>=2||parts[0]+parts[1]+parts[2]+parts[3]<=0)return;
		Var root=(Var)new Node3D();
		root.name_="Refit";
		item.node_.add_child(root);
		Var arrays=ArtShip.New(data.hull_,data.style).refit(parts);
		if(!T(arrays[0][Mesh.ARRAY_VERTEX].is_empty()))ArtForge.render(root,ArtForge.mesh_from(arrays[0],studio.timber),"Gear");
		if(!T(arrays[1][Mesh.ARRAY_VERTEX].is_empty()))item["streamers"]=ArtForge.render(root,ArtForge.mesh_from(arrays[1],studio.flag),"Streamers",false);
		item["gear"]=root;
	}

	public Var _tick(Var obj,Var p,Var yaw)=>_tick(obj,p,yaw,((Var)false));
	public Var _tick(Var obj,Var p,Var yaw,Var live_yaw)
	{
		yaw=tofloat(yaw);live_yaw=tobool(live_yaw);
		if(T(obj.new_)||!T(obj.has("to"))||obj.to.distance_squared_to(p)>625){
			obj.from_=p;
			obj.to=p;
			obj.from_yaw=yaw;
			obj.to_yaw=yaw;
			obj.new_=false;
		}
		else if(T(fresh)){
			obj.from_=obj.to;
			obj.from_yaw=obj.to_yaw;
			obj.to=p;
			obj.to_yaw=yaw;
		}
		if(T(live_yaw)){
			obj.from_yaw=yaw;
			obj.to_yaw=yaw;
		}
		obj.pos=obj.from_.lerp(obj.to,tick_f);
		{Var t2_=obj.node_;t2_.position_=obj.pos;obj.node_=t2_;}
		{Var t4_=obj.node_;Var t3_=t4_.rotation;t3_.y=-lerp_angle(obj.from_yaw,obj.to_yaw,tick_f);t4_.rotation=t3_;}
		return default;
	}

	// Gleiche Zwischenlage für Werte ohne Knoten (Deckposition einer Figur, Stampfen und Krängen eines Schiffs).
	public Var _tick_value(Var obj,Var key,Var value)=>_tick_value(obj,key,value,((Var)false));
	public Var _tick_value(Var obj,Var key,Var value,Var reset)
	{
		reset=tobool(reset);
		Var to=key+"_to";
		Var from=key+"_from";
		if(T(reset)||!T(obj.has(to))||obj[to].distance_squared_to(value)>4.0){
			obj[from]=value;
			obj[to]=value;
		}
		else if(T(fresh)){
			obj[from]=obj[to];
			obj[to]=value;
		}
		return obj[from].lerp(obj[to],tick_f);
	}

	public Var _net_clock(Var v,Var dt)
	{
		dt=tofloat(dt);
		// Serverzeit aus dem Schrittzähler (u32, exakt) statt aus age (float32, wird mit der Laufzeit ungenau).
		net_stamp=tofloat(v.get("tick",0))/SERVER_HZ;
		if(T(fresh)){
			Var off=net_stamp-runtime;
			if(!T(net_synced)||absf(off-net_target)>0.35){
				net_target=off;
				net_offset=off;
				net_synced=true;
			}
			else {net_target+=(off-net_target)*0.08;}
		}
		// Die Zeichenuhr gleitet zum Ziel, höchstens 5 % schneller oder langsamer als die Echtzeit (kein Ruck je Paket).
		net_offset=move_toward(net_offset,net_target,dt*0.05);
		net_time=runtime+net_offset-NET_DELAY;
		return default;
	}

	public Var _timeline(Var obj,Var p,Var yaw)
	{
		yaw=tofloat(yaw);
		Var hist=obj.get("hist",A());
		if(T(obj.new_)||(!T(hist.is_empty())&&hist[-1][1].distance_squared_to(p)>625.0)){
			// Neu oder versetzt (Wiedereinstieg, Hafen): sofort dort.
			hist=A(A(net_stamp,p,yaw));
			obj.new_=false;
		}
		else if(T(hist.is_empty())){
			// Vom Deck ins Wasser oder bisher nachgezogen: von der gezeigten Lage aus weiter.
			hist=(net_stamp>net_time+0.02?A(A(net_time,obj.pos,-obj.node_.rotation.y),A(net_stamp,p,yaw)):A(A(net_stamp,p,yaw)));
		}
		else if(T(fresh)&&net_stamp>hist[-1][0])hist.append(A(net_stamp,p,yaw));
		while(hist.size()>2&&hist[1][0]<=net_time)hist.pop_front();
		obj.hist=hist;
		Var a=hist[0];
		Var pos=a[1];
		Var face=tofloat(a[2]);
		if(hist.size()>1&&net_time>a[0]){
			Var b=hist[1];
			Var span=maxf(b[0]-a[0],0.001);
			Var f=(net_time-a[0])/span;
			if(f<=1.0){
				pos=a[1].lerp(b[1],f);
				face=lerp_angle(a[2],b[2],f);
			}
			else{
				// Puffer leer (Paketverlust): höchstens 0,15 s in Bewegungsrichtung weiter.
				pos=b[1]+(b[1]-a[1])*minf(f-1.0,0.15/span);
				face=b[2];
			}
		}
		obj.pos=pos;
		{Var t5_=obj.node_;t5_.position_=pos;obj.node_=t5_;}
		{Var t7_=obj.node_;Var t6_=t7_.rotation;t6_.y=-face;t7_.rotation=t6_;}
		return default;
	}

	public Var _blend(Var obj,Var p,Var yaw,Var a)
	{
		yaw=tofloat(yaw);a=tofloat(a);
		if(T(obj.new_)||obj.pos.distance_squared_to(p)>625){
			obj.pos=p;
			obj.new_=false;
			{Var t9_=obj.node_;Var t8_=t9_.rotation;t8_.y=-yaw;t9_.rotation=t8_;}
		}
		else{
			obj.pos=obj.pos.lerp(p,a);
			{Var t11_=obj.node_;Var t10_=t11_.rotation;t10_.y=lerp_angle(obj.node_.rotation.y,-yaw,a);t11_.rotation=t10_;}
		}
		{Var t12_=obj.node_;t12_.position_=obj.pos;obj.node_=t12_;}
		return default;
	}

	// A foreign ship rides on the same waves as the own one. Springs give it weight: it follows the surface
	// with a delay, leans out of the turn and rocks after a hit.
	public Var _ride(Var item,Var n,Var swell,Var dt)
	{
		double step=System.Math.Min(dt.R,0.05),rough=swell.R,t=tide.R,yaw=-item.node_.rotation.y.R;
		if(!T(item.has("sway"))){
			item.sway=A(0.0,0.0,0.0,0.0,0.0,0.0);
			item.sway_yaw=yaw;
			item.sway_life=n.life;
		}
		double w=SimBook.WIDTH[n.hull_].R*0.31,l=SimBook.LENGTH[n.hull_].R*0.34,x=item.pos.x.R,z=item.pos.z.R;
		double c=System.Math.Cos(yaw),q=System.Math.Sin(yaw);
		double fore=SimSailing.Level(x+l*q,z-l*c,t,rough),aft=SimSailing.Level(x-l*q,z+l*c,t,rough);
		double star=SimSailing.Level(x+w*c,z+w*q,t,rough),port=SimSailing.Level(x-w*c,z-w*q,t,rough);
		double turn=step>0?wrapf(yaw-item.sway_yaw.R,-PI,PI).R/step:0.0;
		item.sway_yaw=yaw;
		Var sway=item.sway;
		double lean=System.Math.Clamp(-turn*n.speed.R*0.022,-0.14,0.14);
		if(n.life<item.sway_life)sway[5]+=(n.id.I%2==0?0.3:-0.3)*System.Math.Min(1.0,6.0/l);
		item.sway_life=n.life;
		double[] goal={(fore+aft+star+port)/4,(fore-aft)/(2*l),(port-star)/(2*w)+lean};
		double[] stiff={16.0,11.0,7.0};
		for(int i=0;i<3;i++){
			double at=sway[i*2].R,v=sway[i*2+1].R;
			v+=(stiff[i]*(goal[i]-at)-0.7*System.Math.Sqrt(stiff[i])*v)*step;
			at+=v*step;
			sway[i*2]=at;
			sway[i*2+1]=v;
		}
		var node=item.node_;
		var spot=node.position_;spot.y=spot.y+sway[0];node.position_=spot;
		var tilt=node.rotation;tilt.x=sway[2]+n.speed*0.0014;tilt.z=-sway[4];node.rotation=tilt;
		return default;
	}

	// Neubauten auf den Hellingen. Jeder Spieler hat höchstens einen.
	public Var _docks(Var meta,Var eye)
	{
		Var seen=D();
		foreach(Var id in Iter(meta)){
			Var o=meta[id].get("order",A());
			if(o.size()<4||o[1]<0||o[1]>=world.islands.size())continue;
			Var spot=SimChart.berth(world.islands[o[1]],o[2],o[0]);
			Var dist=eye.distance_to(spot);
			if(dist>300.0)continue;
			Var lod=(dist<70.0?((Var)0):(dist<150.0?((Var)1):((Var)2)));
			Var key=hash(A(o[0],o[3],meta[id].style,lod));
			seen[id]=true;
			if(T(docks.has(id))&&docks[id].key_!=key&&budget>0){
				(docks[id].node_).queue_free();
				docks.erase(id);
			}
			if(!T(docks.has(id))){
				if(budget<=0)continue;
				Var node=studio.ship(Me,o[0],meta[id].style,lod,o[3]);
				node.name_="Newbuild";
				node.position_=Vec3(spot.x,ArtShip.LIFT,spot.y);
				{Var t19_=node.rotation;t19_.y=-SimChart.berth_yaw();node.rotation=t19_;}
				docks[id]=D("node",node,"key",key);
				budget-=1;
			}
			{Var t22_=docks[id];Var t21_=t22_.node_;Var t20_=t21_.position_;t20_.y=ArtShip.LIFT+0.025*sin(runtime*1.1+id);t21_.position_=t20_;t22_.node_=t21_;}
		}
		foreach(Var id2 in Iter(docks.keys())){
			if(!T(seen.has(id2))){
				(docks[id2].node_).queue_free();
				docks.erase(id2);
			}
		}
		return default;
	}

	public Var _clear_absent(Var objects,Var current)
	{
		foreach(Var id in Iter(objects.keys())){
			if(!T(current.has(id))){
				(objects[id].node_).queue_free();
				objects.erase(id);
			}
		}
		return default;
	}

	public Var _spawn_enemy(Var n,Var far)
	{
		far=tobool(far);
		Var id=n.id;
		if(In(n.kind,A(1,2,6))){
			Var pattern=(n.kind==1?A(1,2,3,1):(n.kind==6?A(5,3,5,5):A(2,1,1,3)));
			if(n.kind==6&&T(n.get("boss",false)))pattern=A(5,1,3,5);
			Var boat=_ship(id,n.hull_,pattern,(T(far)?((Var)2):(T(n.boarded)?((Var)0):((Var)1))));
			boat.kind=n.kind;
			return boat;
		}
		Var obj=default;
		if(n.kind==7)obj=ArtFauna.kraken(Me,studio);
		else if(n.kind==4&&T(n.get("boss",false)))obj=ArtFauna.colossus(Me,studio);
		else if(n.kind==3)obj=ArtFauna.leviathan(Me,studio);
		else if(n.kind==5)obj=ArtFauna.crab(Me,studio);
		else{
			obj=(Var)ArtSailor.New();
			add_child(obj);
			Var outfit=A(3,0,3,3,4,3,2,2);
			if(n.kind==0)outfit=A(A(2,2,1,2,1,5,1,0),A(4,0,0,3,5,1,2,2),A(1,1,2,0,1,3,0,1),A(3,0,1,1,5,1,0,0))[posmod(n.id,4)];
			obj.setup(studio,outfit,A(10,(n.kind==4?((Var)11):((Var)(-1))),-1),(T(far)?((Var)1):((Var)0)));
			if(n.kind==4)obj.scale_=Vector3.ONE*1.18;
		}
		return D("node",obj,"kind",n.kind,"far",far,"boss",n.get("boss",false),"new",true,"id",id,"pos",Vector3.ZERO,"last",0.0);
	}

	// Eroberte Schiffe im Geschwader. Rumpf und Segel tragen die Farben des Besitzers.
	void _consorts(Var dt,Var v,Var meta,Var swell,Var blend)
	{
		Var all=v.get("escorts",D());
		_clear_absent(escorts,all);
		foreach(Var e in Iter(all.values())){
			double gap=v.me_.p.distance_to(e.p).R;
			if(In(e.id,escorts)&&budget>0){
				Var lod=escorts[e.id].lod;
				if(lod==2&&gap<76||lod==1&&gap>90){
					escorts[e.id].node_.queue_free();
					escorts.erase(e.id);
				}
			}
			if(!In(e.id,escorts)){
				if(budget<=0)continue;
				escorts[e.id]=_ship(e.id,e.hull_,In(e.owner_,meta)?meta[e.owner_].style:A(2,1,1,3),gap>82?2:1);
				budget-=1;
			}
			_blend(escorts[e.id],SimBook.vec(e.p,0.0),e.yaw,blend);
			_ride(escorts[e.id],e,swell,dt);
		}
	}

	public Var _enemies(Var dt,Var v,Var swell,Var blend)
	{
		dt=tofloat(dt);swell=tofloat(swell);blend=tofloat(blend);
		_clear_absent(enemies,v.mobs);
		foreach(Var n in Iter(v.mobs.values())){
			Var far=v.me_.p.distance_squared_to(n.p)>58*58;
			Var naval=In(n.kind,A(1,2,6));
			if(In(n.id,enemies)&&T(naval)&&budget>0){
				Var lod=enemies[n.id].lod;
				Var dist=v.me_.p.distance_to(n.p);
				if((lod==2&&dist<51)||(lod==1&&dist>79)||(lod==1&&T(n.boarded))||(lod==0&&!T(n.boarded))){
					(enemies[n.id].node_).queue_free();
					enemies.erase(n.id);
				}
			}
			else if(In(n.id,enemies)&&budget>0&&((enemies[n.id].node_).O_ is ArtSailor)){
				Var span=v.me_.p.distance_to(n.p);
				if(T(enemies[n.id].far)&&span<52.0||!T(enemies[n.id].far)&&span>66.0){
					(enemies[n.id].node_).queue_free();
					enemies.erase(n.id);
				}
			}
			if(!T(enemies.has(n.id))){
				if(budget<=0)continue;
				enemies[n.id]=_spawn_enemy(n,far);
				budget-=1;
			}
			Var item=enemies[n.id];
			Var y=n.y;
			Var t=runtime+tofloat(n.id)*0.104;
			if(n.kind==5)y+=absf(sin(t*8))*0.061;
			if(In(n.kind,A(3,7)))y+=SimSailing.surface(n.p,tide,swell);
			_blend(item,SimBook.vec(n.p,y),n.yaw,blend);
			if(T(naval)){
				_ride(item,n,swell,dt);
				if(T(n.boarded)&&!T(item.has("captain"))){
					Var actor=(Var)ArtSailor.New();
					item.node_.add_child(actor);
					actor.setup(studio,A(3,0,0,0,1,5,2,1),A(10,(n.kind==6?((Var)11):((Var)(-1))),-1));
					actor.position_=SimBook.vec(SimBook.CAPTAIN_SPOT,SimBook.DECK);
					Var canvas=item.node_.get_node("Canvas");
					Var cloth=studio.cloth.duplicate();
					cloth.set_shader_parameter("surface_area",Vec4(0.05,0.05,0.0,0.0));
					canvas.material_override=cloth;
					{Var t23_=actor.rotation;t23_.y=PI;actor.rotation=t23_;}
					item.captain=actor;
				}
				if(T(item.has("captain"))){
					{Var t24_=item.captain;t24_.visible=tobool(n.boarded);}
					// Beim Entern hängt die Heckflagge sonst genau vor der Kamera.
					{Var flags=item.node_.get_node("Pennants");flags.visible=!T(n.boarded);}
					if(T(n.boarded)){
						Var captain=item.captain;
						// Im Duell geht der Kapitän übers Deck.
						int stance=NetWire.stance(n.get("crew",0));
						Var spot=item.get("spot",SimBook.CAPTAIN_SPOT),walk=n.get("cap",SimBook.CAPTAIN_SPOT)-spot;
						spot+=walk*(1.0-exp(-dt*11.0));
						item["spot"]=spot;
						bool steps=stance>=0&&walk.length()>0.055;
						foreach(Var foe in Iter(v.players.values())){
							if(foe.deck!=n.id)continue;
							Var local=((foe.p-SimBook.captain_at(n))).rotated(-n.yaw);
							{Var t25_=captain.rotation;t25_.y=lerp_angle(captain.rotation.y,-SimBook.heading(local),1.0-exp(-dt*12.0));captain.rotation=t25_;}
							break;
						}
						Var strike=sin(PI*clampf(n.action_/0.58,0.0,1.0));
						captain.position_=SimBook.vec(spot+SimBook.fwd(-captain.rotation.y)*strike*0.43,SimBook.DECK);
						{Var t26_=captain.rotation;t26_.z=0.21*sin(PI*n.hit/0.22);captain.rotation=t26_;}
						captain.pose(dt,(T(n.get("crew",0)&128)?((Var)10):stance==SimBattle.PARRY?((Var)7):steps?((Var)1):((Var)0)),minf(0.29,n.action_*0.5),n.rank%3,true);
					}
				}
				_deckhands(item,n,dt,v);
			}
			else if(n.kind==5){
				{Var t28_=item.node_.get_node("Claws");Var t27_=t28_.rotation;t27_.x=0.21*sin(t*4.85)+n.action_*1.83;t28_.rotation=t27_;}
				{Var t30_=item.node_;Var t29_=t30_.rotation;t29_.z=sin(t*8.4)*0.076;t30_.rotation=t29_;}
			}
			else if(n.kind==3)ArtFauna.pose_wyrm(item.node_,t,n.action_);
			else if(n.kind==7)ArtFauna.pose_kraken(item.node_,t,n.action_,tobool(n.boarded));
			else if(T(item.boss))ArtFauna.pose_colossus(item.node_,t,n.action_,n.speed,tobool(n.boarded));
			else if(!T(far)||frame%4==0)item.node_.pose(dt*(T(far)?((Var)4):((Var)1)),(n.speed>0.4?((Var)1):((Var)0)),minf(n.action_,0.29),0,true);
		}
		return default;
	}

	public Var _ropes(Var v)
	{
		Var lines=A();
		foreach(Var n in Iter(v.mobs.values())){
			if(!In(n.kind,A(1,2,6))||!T(enemies.has(n.id)))continue;
			Var foe=enemies[n.id];
			_white_flag(foe,n);
			if(!T(n.boarded))continue;
			Var best=D();
			Var gap=19.0;
			foreach(Var s in Iter(v.ships.values())){
				if(s.p.distance_to(n.p)<gap&&T(ships.has(s.id))){
					gap=s.p.distance_to(n.p);
					best=s;
				}
			}
			if(T(best.is_empty()))continue;
			Var own=ships[best.id].node_;
			Var side=signf((((n.p-best.p)).rotated(-best.yaw)).x);
			Var back=signf((((best.p-n.p)).rotated(-n.yaw)).x);
			Var w_own=SimBook.WIDTH[_hull_of(best,2)]*0.5;
			Var w_foe=SimBook.WIDTH[n.hull_]*0.5;
			Var l_own=SimBook.LENGTH[_hull_of(best,2)];
			Var l_foe=SimBook.LENGTH[n.hull_];
			for(long _k=0,_ke=3;_k<_ke;_k++){
				Var k=_k;
				Var t=(k-1)*0.24;
				Var a=own.to_global(Vec3(side*w_own*0.93,SimBook.DECK+0.62,l_own*t));
				Var b=foe.node_.to_global(Vec3(back*w_foe*0.93,SimBook.DECK+0.62,l_foe*t*0.8));
				lines.append(A(a,b,0.35+0.03*a.distance_to(b)));
			}
		}
		foreach(Var id in Iter(sailors)){
			Var item=sailors[id];
			if(!T(item.has("crossing"))||item.crossing.size()<4||!T(item.crossing[3]))continue;
			Var deck=item.get("deck_id",0);
			if(!T(enemies.has(deck)))continue;
			Var top=(enemies[deck].node_).to_global(Vec3(0,SimBook.DECK+6.8,-0.4));
			lines.append(A(top,item.node_.global_position+Vector3.UP*1.75,0.0));
		}
		if(T(lines.is_empty())){
			if(T(rope_mesh))rope_mesh.visible=false;
			return default;
		}
		if(!T(rope_mesh)){
			rope_mesh=(Var)new MeshInstance3D();
			rope_mesh.mesh_=(Var)new ImmediateMesh();
			rope_mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			Var mat=(Var)new StandardMaterial3D();
			mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
			mat.vertex_color_use_as_albedo=true;
			mat.cull_mode=BaseMaterial3D.CULL_DISABLED;
			rope_mesh.material_override=mat;
			add_child(rope_mesh);
			rope_mesh.top_level=true;
		}
		rope_mesh.visible=true;
		Var cam=get_viewport().get_camera_3d();
		Var eye=(T(cam)?cam.global_position:Vector3.ZERO);
		Var mesh=rope_mesh.mesh_;
		mesh.clear_surfaces();
		mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLES);
		foreach(Var line in Iter(lines)){
			Var a2=line[0];
			Var b2=line[1];
			Var sag=tofloat(line[2]);
			Var prev=a2;
			for(long _j=1,_je=11;_j<_je;_j++){
				Var j=_j;
				Var f=j/10.0;
				Var q=a2.lerp(b2,f)-Vector3.UP*sag*4.0*f*(1.0-f);
				Var along=q-prev;
				Var wide=along.cross(eye-prev).normalized()*0.035;
				foreach(Var c in Iter(A(prev-wide,prev+wide,q+wide,prev-wide,q+wide,q-wide))){
					mesh.surface_set_color(ROPE);
					mesh.surface_add_vertex(c);
				}
				prev=q;
			}
			// Haken am Ende: kleines Kreuz aus Eisen.
			if(sag>0.0){
				Var hook=Col(0.22,0.22,0.24);
				foreach(Var axis in Iter(A(Vec3(0.16,0,0),Vec3(0,0,0.16)))){
					Var up=Vector3.UP*0.035;
					foreach(Var c2 in Iter(A(b2-axis-up,b2-axis+up,b2+axis+up,b2-axis-up,b2+axis+up,b2+axis-up))){
						mesh.surface_set_color(hook);
						mesh.surface_add_vertex(c2);
					}
				}
			}
		}
		mesh.surface_end();
		return default;
	}

	public Var _hull_of(Var ship,Var fallback)
	{
		fallback=toint(fallback);
		if(T(ships.has(ship.id)))return toint(clampi(ships[ship.id].get("hull",fallback),0,5));
		return toint(fallback);
	}

	public Var _white_flag(Var foe,Var n)
	{
		Var struck=(toint(n.get("crew",0))&128)!=0&&T(tobool(n.boarded));
		if(!T(struck)){
			if(T(foe.has("white"))){{Var t31_=foe.white;t31_.visible=false;}}
			return default;
		}
		if(!T(foe.has("white"))){
			Var pole=(Var)new Node3D();
			Var stick=(Var)new MeshInstance3D();
			Var cyl=(Var)new CylinderMesh();
			cyl.top_radius=0.03;
			cyl.bottom_radius=0.035;
			cyl.height_=2.6;
			stick.mesh_=cyl;
			{Var t32_=stick.position_;t32_.y=1.3;stick.position_=t32_;}
			Var wood=(Var)new StandardMaterial3D();
			wood.albedo_color=Col(0.36,0.25,0.15);
			stick.material_override=wood;
			pole.add_child(stick);
			Var cloth=(Var)new MeshInstance3D();
			Var quad=(Var)new QuadMesh();
			quad.size_=Vec2(1.0,0.66);
			cloth.mesh_=quad;
			cloth.position_=Vec3(0.52,2.22,0);
			Var white=(Var)new StandardMaterial3D();
			white.albedo_color=Col(0.97,0.96,0.92);
			white.cull_mode=BaseMaterial3D.CULL_DISABLED;
			cloth.material_override=white;
			cloth.name_="Cloth";
			pole.add_child(cloth);
			foe.node_.add_child(pole);
			pole.position_=SimBook.vec(SimBook.CAPTAIN_SPOT+Vec2(0.45,0.3),SimBook.DECK);
			foe.white=pole;
		}
		{Var t33_=foe.white;t33_.visible=true;}
		Var cloth2=foe.white.get_node("Cloth");
		{Var t34_=cloth2.rotation;t34_.y=0.25*sin(runtime*3.1);cloth2.rotation=t34_;}
		{Var t35_=cloth2.rotation;t35_.x=0.06*sin(runtime*4.7);cloth2.rotation=t35_;}
		return default;
	}

	public Var _deckhands(Var item,Var n,Var dt,Var v)
	{
		dt=tofloat(dt);
		Var bits=toint(n.get("crew",0));
		if(!T(n.boarded)&&!T(item.has("hands")))return default;
		if(!T(item.has("hands"))){
			if((bits&15)==0)return default;
			item.hands=A();
			for(long _i=0,_ie=4;_i<_ie;_i++){
				Var i=_i;
				Var actor=(Var)ArtSailor.New();
				item.node_.add_child(actor);
				actor.setup(studio,HAND_LOOKS[i],A(10,-1,-1));
				actor.visible=false;
				item.hands.append(D("node",actor,"seen",false,"down",0.0,"strike",0.0));
			}
		}
		Var foe=Vector2.INF;
		foreach(Var p in Iter(v.players.values())){
			if(p.deck==n.id){
				foe=p.p;
				break;
			}
		}
		Var struck=(bits&128)!=0;
		for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var h=item.hands[i2];
			Var alive=(bits&(Shl(1,i2)))!=0&&T(tobool(n.boarded));
			if(T(alive)){
				h.seen=true;
				h.down=0.0;
			}
			else if(T(h.seen))h.down+=dt;
			Var show_=T(h.seen)&&(T(alive)||h.down<2.4)&&T(tobool(T(n.boarded)||h.down<2.4));
			{Var t36_=h.node_;t36_.visible=show_;}
			if(!T(show_))continue;
			Var spot=SimBook.hand_spot(n.hull_,i2);
			{Var t37_=h.node_;t37_.position_=SimBook.vec(spot,SimBook.DECK);h.node_=t37_;}
			if(T(alive)&&foe!=Vector2.INF){
				Var local=((foe-n.p)).rotated(-n.yaw);
				{Var t39_=h.node_;Var t38_=t39_.rotation;t38_.y=lerp_angle(h.node_.rotation.y,-SimBook.heading(local-spot),1.0-exp(-dt*10.0));t39_.rotation=t38_;}
			}
			Var striking=T(alive)&&(bits&64)!=0&&((Shr(bits,4))&3)==i2;
			if(T(striking)&&h.strike_<=0.0)h.strike_=0.29;
			h.strike_=maxf(0.0,h.strike_-dt);
			h.node_.pose(dt,(T(alive)?((Var)0):((Var)10)),h.strike_,i2%3,alive);
			if(T(struck)&&T(alive))h.node_.pose(dt,10,0.0,0,false);
		}
		return default;
	}

	public Var _npc_ports(Var dt,Var v)
	{
		dt=tofloat(dt);
		Var port=v.port;
		if(port!=vendor_port){
			foreach(Var vendor in Iter(vendors.values()))vendor.node_.queue_free();
			vendors.clear();
			foreach(Var person in Iter(neighbors))person.queue_free();
			neighbors.clear();
			vendor_port=port;
		}
		if(port<0)return default;
		world.ensure(port);
		Var a=world.islands[port];
		for(long _i=0,_ie=4;_i<_ie;_i++){
			Var i=_i;
			if(!In(i,vendors)&&budget>0){
				Var actor=(Var)ArtSailor.New();
				add_child(actor);
				actor.setup(studio,SimFolk.VENDOR_LOOKS[i]);
				Var pos=a.stalls[i]+Vec2(signf(a.stalls[i].x-a.p.x)*1.13,0);
				actor.position_=SimBook.vec(pos,world.ground(pos)+0.21);
				vendors[i]=D("node",actor,"p",pos);
				budget-=1;
			}
			if(T(vendors.has(i))){
				Var item=vendors[i];
				{Var t41_=item.node_;Var t40_=t41_.rotation;t40_.y=lerp_angle(item.node_.rotation.y,-SimBook.heading(item.p.direction_to(v.me_.p)),1.0-exp(-dt*4.3));t41_.rotation=t40_;}
				Var chatting=people.busy_==200+i;
				item.node_.pose(dt,(T(chatting)?(people.mouth>people.age?((Var)15):((Var)0)):(fposmod(runtime+i*0.93,11.0)<1.9?((Var)9):((Var)0))),0,0,false);
			}
		}
		if(neighbors.size()<3&&budget>0){
			Var j=neighbors.size();
			Var actor2=(Var)ArtSailor.New();
			add_child(actor2);
			Var look=SimFolk.neighbor_look(port,j);
			actor2.setup(studio,look,A(-1,-1,-1),toint(grade==0));
			Var pt=SimBook.doorstep(a,j);
			actor2.position_=SimBook.vec(pt,world.ground(pt));
			actor2.scale_=Vector3.ONE*A(0.93,1.04,0.98)[j];
			neighbors.append(actor2);
			budget-=1;
		}
		foreach(Var j2 in Iter(neighbors.size())){
			Var person2=neighbors[j2];
			Var point=SimBook.doorstep(a,j2);
			Var dist=point.distance_to(v.me_.p);
			Var gaze=point.direction_to((dist<7.0?v.me_.p:a.p+Vec2(0,a.r*0.56)));
			{Var t42_=person2.rotation;t42_.y=lerp_angle(person2.rotation.y,-SimBook.heading(gaze),1.0-exp(-dt*5.0));person2.rotation=t42_;}
			if(people.busy_==100+j2)person2.pose(dt,(people.mouth>people.age?((Var)15):((Var)0)),0.0,0,false);
			else {person2.pose(dt,(dist<10.0&&fposmod(runtime+3*j2,6.0)<1.6?((Var)9):((Var)0)),0.0,0,false);}
		}
		return default;
	}

	public Var _special(Var v,Var d)
	{
		if(T(v.@event.is_empty())||!In(v.@event.kind,A(0,3))||T(v.@event.claimed)||v.@event.p.distance_to(v.me_.p)>196.0){
			if(T(flotsam)){
				flotsam.queue_free();
				flotsam=Nil;
			}
		}
		else{
			if(!T(flotsam)){
				Var m=(Var)ArtForge.New();
				for(long _i=0,_ie=5;_i<_ie;_i++){
					Var i=_i;
					m.box(Vec3((i-2)*0.38,0,0),Vec3(0.36,0.17,2.4),ArtGarden.WOOD);
				}
				ArtGarden.barrel(m,Vec3(-0.49,0.03,0.39),0.88);
				ArtGarden.chest(m,Vec3(0.21,0.083,-0.36),0.93);
				flotsam=ArtForge.render(Me,m.mesh(studio.wood),"Flotsam");
			}
			flotsam.position_=SimBook.vec(v.@event.p,SimSailing.surface(v.@event.p,tide,rough)+0.12);
			{Var t43_=flotsam.rotation;t43_.z=sin(runtime*1.92)*0.056;flotsam.rotation=t43_;}
		}
		if(d.map_>=0){
			Var p=world.marker(d.map_);
			if(p.distance_to(v.me_.p)<39.0){
				if(!T(secret)){
					Var m2=(Var)ArtForge.New();
					foreach(Var s in Iter(A(-1,1)))m2.beam(Vec3(0.65,0.04,0.65*s),Vec3(-0.65,0.04,-0.65*s),0.16,Col("d33626"));
					secret=ArtForge.render(Me,m2.mesh(studio.wood),"Dig");
				}
				secret.position_=SimBook.vec(p,world.ground(p)+0.15);
			}
			else if(T(secret))secret.visible=false;
			if(T(secret))secret.visible=p.distance_to(v.me_.p)<39.0;
		}
		else if(T(secret)){
			secret.queue_free();
			secret=Nil;
		}
		return default;
	}

	public Var birds(Var dt,Var center,Var submerged)
	{
		dt=tofloat(dt);submerged=tobool(submerged);
		if(T(title))runtime+=dt;
		Var t=runtime;
		if(bird_center.distance_squared_to(center)>9000)bird_center=center;
		bird_center=bird_center.lerp(center,1-exp(-0.21*dt));
		foreach(Var i in Iter(flock.size())){
			Var g=flock[i];
			g.visible=!T(submerged)&&(T(title)||grade>0);
			if(!T(g.visible))continue;
			Var a=t*(0.16+i*0.005)+i*2.39;
			Var pos=Vec3(sin(a)*(19.5+i*1.42),9.2+i*1.03+sin(a*2.03)*1.2,cos(a)*22);
			if(T(title))pos.z-=24.0;
			else {pos.y=8.2+(pos.y-8.0)*0.36;}
			g.position_=Vec3(bird_center.x,0,bird_center.z)+pos;
			g.rotation=Vec3(cos(a)*0.09,a-PI*0.5,sin(a*3.1)*0.25+0.18);
			{Var t44_=g.scale_;t44_.y=0.69+0.44*sin(t*5.5+i);g.scale_=t44_;}
		}
		foreach(Var i2 in Iter(school.size())){
			Var fish=school[i2];
			fish.visible=submerged;
			if(!T(submerged))continue;
			Var az=t*0.78+i2*1.113;
			fish.position_=Vec3(center.x+sin(az)*(3.1+i2*0.33),-2.85+1.09*sin(az*0.74),center.z+cos(az)*(4.7+i2*0.26));
			{Var t45_=fish.rotation;t45_.y=az-PI*0.5+sin(az*16.0)*0.19;fish.rotation=t45_;}
			{Var t46_=fish.rotation;t46_.x=cos(az)*0.276;fish.rotation=t46_;}
		}
		return default;
	}

	public Var update(Var dt,Var v,Var meta,Var d,Var swell)=>update(dt,v,meta,d,swell,((Var)false));
	public Var update(Var dt,Var v,Var meta,Var d,Var swell,Var net)
	{
		dt=tofloat(dt);swell=tofloat(swell);net=tobool(net);
		tide=v.age;
		rough=swell;
		runtime+=dt;
		frame+=1;
		budget=(grade>0?((Var)2):((Var)1));
		Var me=v.me_;
		Var blend=1-exp(-dt*(T(net)?((Var)19.0):((Var)41.0)));
		fresh=v.age!=tick_age;
		if(T(fresh)){
			// Unter 60 Bildern je Sekunde fallen manchmal zwei Rechenschritte in ein Bild. Die Zwischenlage zählt sie mit, sonst ruckelt alles.
			tick_span=System.Math.Max(1,System.Math.Min(8,System.Math.Round((v.age.R-tick_age.R)*Engine.physics_ticks_per_second.R)));
			tick_age=v.age;
			tick_seen=runtime;
		}
		// Pausiert oder im Netz: letzte Lage zeigen.
		tick_f=(T(net)||runtime-tick_seen>0.034?((Var)1.0):(tick_span-1+clampf(Engine.get_physics_interpolation_fraction(),0.0,1.0))/tick_span);
		if(T(net))_net_clock(v,dt);
		_swivels(v,meta);
		_clear_absent(ships,v.ships);
		_clear_absent(sailors,v.players);
		Var ordered=v.ships.keys();
		ordered.erase(me.id);
		ordered.push_front(me.id);
		foreach(Var id in Iter(ordered)){
			if(!In(id,meta)||!In(id,v.ships))continue;
			Var ship=v.ships[id];
			Var data=meta[id];
			Var dist=me.p.distance_to(ship.p);
			Var lod=(dist>82?((Var)2):(dist>38||(grade==0&&id!=me.id)?((Var)1):((Var)0)));
			if(T(ships.has(id))){
				if((ships[id].def!=hash(A(data.hull_,data.style,data.get("build",SimBook.BUILT)))||(lod!=ships[id].lod&&absf(dist-82)>6&&absf(dist-38)>5))&&budget>0){
					(ships[id].node_).queue_free();
					ships.erase(id);
				}
			}
			if(!T(ships.has(id))){
				if(budget<=0&&id!=me.id)continue;
				ships[id]=_ship(id,data.hull_,data.style,lod,data.get("build",SimBook.BUILT));
				{Var t47_=ships[id];t47_.hull_=data.hull_;}
				budget-=1;
			}
			Var item=ships[id];
			if(T(net))_blend(item,SimBook.vec(ship.p,0),ship.yaw,blend);
			else {_tick(item,SimBook.vec(ship.p,0),ship.yaw);}
			if(item.build_<SimBook.BUILT){
				{Var t49_=item.node_;Var t48_=t49_.position_;t48_.y=ArtShip.LIFT+0.03*sin(runtime*1.2+id);t49_.position_=t48_;item.node_=t49_;}
				continue;
			}
			if(id==me.id)_refit(item,data,d.parts,lod);
			Var rig=ship.rig;
			Var motion=Vec3(rig.height_,rig.pitch,rig.roll_);
			if(!T(net))motion=_tick_value(item,"motion",motion);
			{Var t51_=item.node_;Var t50_=t51_.position_;t50_.y=motion.x;t51_.position_=t50_;item.node_=t51_;}
			{Var t53_=item.node_;Var t52_=t53_.rotation;t52_.x=motion.y;t53_.rotation=t52_;}
			{Var t55_=item.node_;Var t54_=t55_.rotation;t54_.z=-motion.z;t55_.rotation=t54_;}
			_rigging(item,ship,data.hull_,(id==me.id?d.hands:A()),dist);
			_sweeps(item,ship,data.hull_,dist,v.age,dt);
			if(dist<83||frame%4==0)_canvas(item,ship,data.hull_,me.deck==id);
		}
		_docks(meta,me.p);
		_enemies(dt,v,swell,blend);
		_consorts(dt,v,meta,swell,blend);
		ordered=v.players.keys();
		ordered.erase(me.id);
		ordered.push_front(me.id);
		foreach(Var id2 in Iter(ordered)){
			if(!In(id2,meta))continue;
			Var p=v.players[id2];
			Var data2=meta[id2];
			Var distance=me.p.distance_to(p.p);
			Var low=distance>35.0;
			Var stale=T(sailors.has(id2))&&id2!=me.id&&budget>0&&(T(sailors[id2].low)&&distance<31.0||!T(sailors[id2].low)&&distance>44.0);
			if(T(sailors.has(id2))&&(T(stale)||sailors[id2].def!=hash(A(data2.look_,data2.gear)))){
				(sailors[id2].node_).queue_free();
				sailors.erase(id2);
			}
			if(!T(sailors.has(id2))){
				if(budget<=0&&id2!=me.id)continue;
				sailors[id2]=_create_sailor(id2,data2,id2==me.id,low);
				budget-=1;
			}
			Var item2=sailors[id2];
			Var mine=id2==me.id;
			if(T(mine)){{Var t56_=item2.node_.mesh_instance;t56_.material_overlay=(p.state_==6||T(ego)||p.deck!=0||p.y<SimTaproom.BELOW?Nil:mat_outline);}}
			{Var t57_=item2.node_;t57_.ego=T(mine)&&T(ego);}
			{Var t58_=item2.node_;t58_.handgun=T(p.get("handgun",false))&&p.deck==0;}
			if(T(mine)){
				// Die Zielkamera sitzt direkt hinter dem Rohr. Hut und Feder dürfen das Visier nicht verdecken.
				Var behind_gun=T(hide_me)||p.get("gun",0)>0&&In(p.deck,v.ships);
				{Var t59_=item2.node_.mesh_instance;t59_.cast_shadow=(T(ego)||T(behind_gun)?((Var)GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY):((Var)GeometryInstance3D.SHADOW_CASTING_SETTING_ON));}
			}
			Var goal=SimBook.vec(p.p,p.y);
			Var vessel=ships.get(p.deck,enemies.get(p.deck,D()));
			Var on_deck=false;
			if(p.deck!=0&&!T(vessel.is_empty())){
				Var boat=v.ships.get(p.deck,v.mobs.get(p.deck,D()));
				if(!T(boat.is_empty())){
					Var previous=item2.get("deck_id",0);
					if(previous!=p.deck&&(p.deck<0||previous<0)&&!T(item2.new_)&&goal.distance_to(item2.pos)<37.0){
						// Entern: am Tau vom Großmast hinüberschwingen. Zurück an Bord: kurzer Sprung.
						Var swing=p.deck<0;
						item2.crossing=A(runtime,item2.pos,clampf(goal.distance_to(item2.pos)*(T(swing)?((Var)0.06):((Var)0.033)),(T(swing)?((Var)0.55):((Var)0.28)),(T(swing)?((Var)0.95):((Var)0.54))),swing);
					}
					Var local=SimBook.vec(((p.p-boat.p)).rotated(-boat.yaw),p.y);
					if(!T(net))local=_tick_value(item2,"deck",local,item2.get("deck_id",0)!=p.deck);
					item2.deck_id=p.deck;
					goal=vessel.node_.to_global(local);
					on_deck=true;
				}
			}
			if(!T(on_deck)){
				item2.deck_id=0;
				item2.erase("crossing");
			}
			else if(T(item2.has("crossing"))){
				Var jump=item2.crossing;
				Var fraction=clampf((runtime-jump[0])/jump[2],0.0,1.0);
				goal=jump[1].lerp(goal,smoothstep(0.0,1.0,fraction))+Vector3.UP*((jump.size()>3&&T(jump[3])?((Var)2.5):((Var)0.88))*sin(PI*fraction));
				if(fraction>=1.0)item2.erase("crossing");
			}
			Var facing=(T(mine)&&T(ego)&&!T(p.helm_)?ego_yaw:p.yaw);
			if(T(on_deck)){
				_blend(item2,goal,facing,1.0);
				item2.erase("to");
				item2.erase("hist");
			}
			else if(T(net)&&!T(mine))_timeline(item2,goal,facing);
			else if(T(net))_blend(item2,goal,facing,blend);
			else {_tick(item2,goal,facing,T(mine)&&T(ego)&&!T(p.helm_));}
			// Geschwindigkeit für die Schwimmanimation aus der gezeichneten Lage (gleichmäßig, auch im Netz).
			Var flow=Vector2.ZERO;
			if(T(item2.has("track"))&&dt>0.0&&item2.pos.distance_squared_to(item2.track_)<25.0){
				Var rate=(item2.pos-item2.track_)/dt;
				flow=Vec2(Vec2(rate.x,rate.z).length(),rate.y);
			}
			item2.track_=item2.pos;
			item2.flow=item2.get("flow",Vector2.ZERO).lerp(flow,1.0-exp(-dt*5.0));
			{Var t60_=item2.node_;t60_.visible=distance<115;}
			if(T(low)&&frame%3!=0)continue;
			{Var t61_=item2.node_;t61_.pace=(p.deck==0&&In(p.state_,A(1,2))?item2.flow.x:((Var)(-1.0)));}
			Var armed=data2.gear[0]>=0||p.act>0||p.deck<0||p.state_==7;
			Var stance=p.state_;
			if(p.y<SimTaproom.BELOW&&p.deck==0){
				// Im Schankraum haben zwei Haltungen aus dem Netz eine andere Bedeutung.
				if(stance==SimTavern.POSE_DANCE)stance=SimFolk.CHEER;
				else if(stance==SimTavern.POSE_WRESTLE){
					stance=SimTaproom.WRESTLE;
					{Var body=item2.node_;body.strain=lerpf(body.strain,p.elev*2.0-1.0,1.0-exp(-dt*9.0));}
				}
			}
			item2.node_.pose(dt*(T(low)?((Var)3.0):((Var)1.0)),(T(item2.has("crossing"))?((Var)3):stance),p.act,p.swing,armed,false,item2.flow);
		}
		Var indoors=room!=Nil&&T(room.live);
		people.visible=!T(indoors);
		if(!T(indoors)){
			_npc_ports(dt,v);
			people.grade=grade;
			people.folk=meta;
			people.who=me.id;
			budget=people.update(dt,v,d,budget);
		}
		_clear_absent(balls,v.balls);
		foreach(Var ball in Iter(v.balls.values())){
			if(!In(ball.id,balls)){
				if(!T(studio.cache.has("shot"))){
					Var f=(Var)ArtForge.New();
					f.ball(Vector3.ZERO,Vector3.ONE*0.24,Col("1c1a20"),7,4);
					f.ball(Vector3.UP*0.09,Vector3.ONE*0.14,Col("ffba4a"),6,3);
					{Var t62_=studio.cache;t62_.shot_=f.mesh(studio.wood);}
				}
				balls[ball.id]=D("node",ArtForge.render(Me,studio.cache.shot_,"Shot",false),"new",true,"pos",Vector3.ZERO);
			}
			_blend(balls[ball.id],SimBook.vec(ball.p,ball.y),0.0,blend);
		}
		_special(v,d);
		_omens(v);
		_ropes(v);
		birds(dt,SimBook.vec(me.p,0),me.state_==6);
		return default;
	}

	// Warnkreise der Bosse. Die Füllung wächst bis zum Einschlag.
	public Var _omen_slot()
	{
		if(!T(studio.cache.has("omen_ring"))){
			Var f=(Var)ArtForge.New();
			f.ring(Vector3.ZERO,Vector3.UP,1.0,0.045,Color.WHITE,40);
			{Var t63_=studio.cache;t63_.omen_ring=f.mesh();}
			Var g=(Var)ArtForge.New();
			g.plane_disc(Vector3.ZERO,Vector3.RIGHT,Vector3.BACK,Color.WHITE,40);
			{Var t64_=studio.cache;t64_.omen_disc=g.mesh();}
		}
		Var root=(Var)new Node3D();
		add_child(root);
		Var parts=A();
		foreach(Var key in Iter(A("omen_ring","omen_disc"))){
			Var mat=(Var)new StandardMaterial3D();
			mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
			mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA;
			mat.cull_mode=BaseMaterial3D.CULL_DISABLED;
			mat.render_priority=12;
			Var obj=ArtForge.render(root,studio.cache[key],key,false);
			obj.material_override=mat;
			obj.layers=4;
			parts.append(obj);
		}
		Var arms=ArtFauna.grip(root,studio);
		return D("node",root,"ring",parts[0],"disc",parts[1],"arms",arms);
	}

	public Var _omens(Var v)
	{
		Var list=v.get("marks",A());
		while(omens.size()<list.size())omens.append(_omen_slot());
		foreach(Var i in Iter(omens.size())){
			Var slot=omens[i];
			{Var t65_=slot.node_;t65_.visible=i<list.size();}
			if(i>=list.size())continue;
			Var m=list[i];
			Var col=OMEN_COLORS[clampi(m.kind,0,3)];
			Var y=(m.kind==0?world.ground(m.p)+0.14:((Var)0.34));
			Var tilt=Basis.IDENTITY;
			if(m.kind==0){
				Var reach=maxf(0.5,m.r)*0.7;
				Var east=world.ground(m.p+Vec2(reach,0))-world.ground(m.p-Vec2(reach,0));
				Var south=world.ground(m.p+Vec2(0,reach))-world.ground(m.p-Vec2(0,reach));
				y=maxf(y,(world.ground(m.p+Vec2(reach,0))+world.ground(m.p-Vec2(reach,0))+world.ground(m.p+Vec2(0,reach))+world.ground(m.p-Vec2(0,reach)))*0.25+0.14);
				Var up=Vec3(-east,2.0*reach,-south).normalized();
				tilt=Frame3(Quat(Vector3.UP,up));
			}
			{Var t66_=slot.node_;t66_.transform=Xform(tilt.scaled_local(Vector3.ONE*maxf(0.5,m.r)),SimBook.vec(m.p,y));}
			Var grip=m.kind==3;
			Var progress=1.0-clampf(m.t/OMEN_TIME[clampi(m.kind,0,3)],0.0,1.0);
			Var pulse=0.5+0.5*sin(runtime*(T(grip)?((Var)9.0):6.0+progress*14.0));
			{Var t67_=slot.ring_.material_override;t67_.albedo_color=Col(col,0.55+0.4*pulse);}
			{Var t69_=slot.ring_;Var t68_=t69_.rotation;t68_.y=runtime*(T(grip)?((Var)1.6):((Var)0.4));t69_.rotation=t68_;}
			{Var t70_=slot.disc;t70_.visible=!T(grip);}
			{Var t71_=slot.arms;t71_.visible=grip;}
			if(T(grip)){
				{Var t72_=slot.arms;t72_.scale_=Vector3.ONE/maxf(0.5,m.r);}
				for(long _side=0,_sidee=2;_side<_sidee;_side++){
					Var side=_side;
					{Var t73_=slot.arms.get_child(side);t73_.position_=Vec3((T(side)?((Var)1.0):((Var)(-1.0)))*(m.r+0.3),-0.6,0);}
				}
				ArtFauna.pose_grip(slot.arms,runtime);
			}
			{Var t74_=slot.disc;t74_.scale_=Vector3.ONE*maxf(0.04,progress);}
			{Var t75_=slot.disc.material_override;t75_.albedo_color=Col(col,0.22+0.25*progress);}
		}
		return default;
	}

	public Var _cord(Var parent,Var a,Var b,Var steel)
	{
		steel=tobool(steel);
		Var tube=(Var)new MeshInstance3D();
		Var shape=(Var)new CylinderMesh();
		shape.radial_segments=7;
		shape.rings=0;
		shape.top_radius=(T(steel)?((Var)0.052):((Var)0.041));
		shape.bottom_radius=shape.top_radius;
		shape.height_=a.distance_to(b);
		Var mat=(Var)new StandardMaterial3D();
		mat.albedo_color=Col((T(steel)?((Var)"4a5364"):((Var)"e5b46d")));
		mat.metallic=(T(steel)?((Var)0.65):((Var)0.0));
		shape.material=mat;
		tube.mesh_=shape;
		parent.add_child(tube);
		tube.position_=(a+b)*0.5;
		tube.quaternion=Quat(Vector3.UP,a.direction_to(b));
		return tube;
	}

	public Var _rigging(Var item,Var s,Var hull,Var hands,Var dist)
	{
		hull=toint(hull);dist=tofloat(dist);
		Var boat=item.node_;
		Var width=SimBook.WIDTH[hull];
		Var length=SimBook.LENGTH[hull];
		Var key=hash(A(s.line_,s.anchor,s.winch,hands,dist<46));
		if(item.get("rig_key",-1)!=key){
			item.rig_key=key;
			if(T(item.has("rig")))item.rig.queue_free();
			item.rig=(Var)new Node3D();
			boat.add_child(item.rig);
			item.crew_=A();
			if(dist>=46)return default;
			if(T(s.line_)){
				Var port=world.port_at(s.p);
				if(port>=0){
					Var off=world.dock(port)-s.p;
					foreach(Var sign_dir in Iter(A(-1,1))){
						Var end=((off+Vec2(-signf(off.x)*1.58,sign_dir*5.7))).rotated(-s.yaw);
						Var start=Vec3(signf(end.x)*width*0.39,1.52,signf(end.y)*length*0.31);
						Var finish=SimBook.vec(end,SimBook.PIERY+0.29);
						Var mid=(start+finish)*0.5-Vector3.UP*0.16;
						_cord(item.rig,start,mid,false);
						_cord(item.rig,mid,finish,false);
					}
				}
			}
			else if(T(s.anchor)||s.winch!=0){
				Var bow=Vec3(width*0.17,1.57,-length*0.46);
				_cord(item.rig,bow,bow+Vec3(0.5,-2.35,-1.7),true);
				for(long _i=0,_ie=8;_i<_ie;_i++){
					Var i=_i;
					Var link=bow+Vec3(0.5,-2.35,-1.7)*(i/10.0);
					_cord(item.rig,link-Vector3.RIGHT*0.088,link+Vector3.RIGHT*0.088,true);
				}
			}
			foreach(Var j in Iter(hands)){
				Var actor=(Var)ArtSailor.New();
				item.rig.add_child(actor);
				actor.setup(studio,SimFolk.VENDOR_LOOKS[j]);
				actor.position_=Vec3(width*(T(j%2)?((Var)0.27):((Var)(-0.27))),SimBook.DECK,length*(j<2?((Var)(-0.19)):((Var)0.09)));
				{Var t76_=actor.rotation;t76_.y=(T(j%2)?((Var)0.38):((Var)(-0.38)));actor.rotation=t76_;}
				item.crew_.append(actor);
			}
		}
		if(frame%3==0){
			foreach(Var actor2 in Iter(item.crew_))actor2.pose(0.05,0,0,0,false);
		}
		return default;
	}

	public Var _sweeps(Var item,Var s,Var hull,Var dist,Var t,Var dt)
	{
		hull=toint(hull);dist=tofloat(dist);t=tofloat(t);dt=tofloat(dt);
		Var @out=T(s.rig.get("rowing",false))&&dist<62.0;
		if(!T(item.has("oars"))){
			if(!T(@out))return default;
			item.oars=A();
			item.deploy=0.0;
			Var key="sweep";
			if(!T(studio.cache.has(key))){
				Var m=(Var)ArtForge.New();
				m.tube(Vec3(-0.25,0,0),Vec3(1.86,0,0),0.049,0.058,Col("68371d"),8);
				m.box(Vec3(1.86,0,0),Vec3(0.88,0.082,0.253),Col("a75e31"));
				foreach(Var x in Iter(A(1.54,2.1)))m.box(Vec3(x,0,0),Vec3(0.056,0.095,0.266),Col("e5a84c"));
				m.tube(Vec3(-0.025,0,0),Vec3(0.08,0,0),0.09,0.09,Col("cb8e43"),8);
				{Var t77_=studio.cache;t77_[key]=m.mesh(studio.timber);}
			}
			Var count=2+floori(hull/2.0);
			foreach(Var side in Iter(A(-1,1))){
				foreach(Var i in Iter(count)){
					Var handle=ArtForge.render(item.node_,studio.cache[key],"Sweep");
					handle.position_=Vec3(side*SimBook.WIDTH[hull]*0.458,0.92,SimBook.LENGTH[hull]*((i+0.5)/count-0.5)*0.49);
					item.oars.append(A(handle,side));
				}
			}
		}
		item.deploy=move_toward(item.deploy,tofloat(@out),dt*4.0);
		Var reach=smoothstep(0.0,1.0,item.deploy);
		foreach(Var pair in Iter(item.oars)){
			Var paddle=pair[0];
			Var side2=pair[1];
			paddle.visible=reach>0.01;
			if(!T(paddle.visible))continue;
			Var cycle=t*5.2;
			Var direction=Vec3(side2,-0.45-0.29*sin(cycle),-0.51*cos(cycle));
			paddle.quaternion=Quat(Vector3.RIGHT,direction.normalized());
			paddle.scale_=Vec3(reach*(1.0+hull*0.055),1.0,1.0);
		}
		return default;
	}

	public Var _swivels(Var v,Var meta)
	{
		swivels.clear();
		foreach(Var p in Iter(v.players.values())){
			Var post=p.get("gun",0);
			if(post<=0||!In(p.deck,v.ships)||!In(p.deck,meta))continue;
			Var stations=SimBook.gun_stations(meta[p.deck].hull_);
			if(post>stations.size())continue;
			Var side=stations[post-1][0];
			Var angle=-wrapf(p.yaw-v.ships[p.deck].yaw-side*PI*0.5,-PI,PI);
			Var pair=swivels.get(p.deck,Vector2.ZERO);
			if(side<0)pair.x=angle;
			else {pair.y=angle;}
			swivels[p.deck]=pair;
		}
		return default;
	}

	public Var _canvas(Var item,Var s,Var hull,Var onboard)
	{
		if(!T(item.has("cloth"))){
			foreach(Var pair in Iter(A(A("Canvas","cloth",studio.cloth),A("Hull","wood",studio.vessel_),A("Pennants","flag",studio.flag)))){
				item[pair[1]]=pair[2].duplicate();
				{Var t78_=item.node_.get_node(pair[0]);t78_.material_override=item[pair[1]];}
			}
		}
		// Neue Wimpel wehen im selben Wind wie die Flaggen.
		if(T(item.has("streamers"))&&item["streamers"]!=Nil){
			{Var t=item["streamers"];t.material_override=item.flag;}
			item["streamers"]=Nil;
		}
		Var r=s.rig;
		Var trim=r.trim;
		Var angles=Vec4(trim[0]-PI/2+0.19,trim[1]-PI/2+(hull<2?((Var)0.19):((Var)0.07)),trim[2]*0.26,trim[3]);
		item.cloth.set_shader_parameter("yards",angles);
		item.wood.set_shader_parameter("yards",angles);
		item.wood.set_shader_parameter("wheel_angle",-r.rudder*0.68);
		Var aim=swivels.get(item.id,Vector2.ZERO);
		if(item.get("aim",Vector2.ZERO)!=aim){
			item.aim_=aim;
			item.wood.set_shader_parameter("battery",Vec4(aim.x,aim.y,0,0));
		}
		if(T(item.has("discharge"))){
			Var t=runtime-item.discharge;
			item.wood.set_shader_parameter("recoil",item.bank*smoothstep(0.0,0.062,t)*(1.0-smoothstep(0.09,0.58,t)));
			if(t>0.58)item.erase("discharge");
		}
		item.cloth.set_shader_parameter("surface_area",Vec4(r.area_[0],r.area_[1],r.area_[2],r.area_[3]));
		item.cloth.set_shader_parameter("fill",Vec4(r.pressure[0],r.pressure[1],r.pressure[2],r.pressure[3]));
		item.cloth.set_shader_parameter("onboard",T(onboard)&&T(ego));
		Var local=((r.air-r.vel)).rotated(-s.yaw);
		item.flag.set_shader_parameter("turn",atan2(local.x,local.y)+0.513);
		item.flag.set_shader_parameter("flutter",clampf(local.length()*0.16,0.0,1.45));
		return default;
	}
}
}
