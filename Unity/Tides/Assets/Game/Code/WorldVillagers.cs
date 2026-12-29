#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Zeichnet die Bewohner der nächsten Insel. Wo sie sind und was sie tun, rechnet SimFolk.cs aus der Weltzeit aus.</summary>
public sealed class WorldVillagers : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LIMIT=A(5,8,13,19);
	public static readonly Var REACH=A(48.0,64.0,84.0,96.0);
	public const long HENS=4;
	// So viele Mitarbeiter im Werfthafen kommen je Grafikstufe dazu.
	public static readonly Var TEAM=A(3,5,8,12);
	public static readonly Var WOOD=Col("8a5d3b");
	public static readonly Var IRON=Col("9fb0b8");
	public Var studio;
	public Var world;
	public Var grade=2;
	public Var isle=-1;
	// Nummer -> {node, person, p, yaw, act, far, hail, said, words, until, ...}
	public Var cast=D();
	public Var hens=A();
	// Mit wem der Spieler gerade spricht. Dieser Bewohner bleibt stehen und wendet sich zu.
	public Var busy=-1;
	// Weltzeit, bis zu der er spricht.
	public Var mouth=0.0;
	public Var parley;
	public Var clock=0.0;
	public Var age=-1.0;
	public Var seen=-1.0;
	public Var stale=0.0;
	public Var tick=0;
	public Var wanted=A();
	// Öffentliche Daten der Mitspieler und eigene Nummer, für die Leute im Werfthafen.
	public Var folk=D();
	public Var who=0;
	// Mitarbeiter in der Nähe: Nummer -> Person.
	public Var team=D();
	// Frühester nächster Zuruf, damit nicht alle zugleich reden.
	public Var next_word=0.0;
	// Lagerfeuer am Dorfplatz: Flammen und flackerndes Licht. dark setzt die Bühne.
	public Var fire;
	public Var dark=0.0;

	public WorldVillagers()
	{
	}
	public static WorldVillagers New()=>new WorldVillagers();

	public Var setup(Var art,Var chart,Var q)
	{
		q=toint(q);
		studio=art;
		world=chart;
		grade=q;
		name="Villagers";
		return default;
	}

	public Var nodes()
	{
		return cast.values().map(Lam(_q0=>{Var item=Arg(_q0,0);return item.node_;}));
	}

	public Var act_of(Var id,Var i)
	{
		id=toint(id);i=toint(i);
		return toint((id==isle&&T(cast.has(i))?cast[i].act:((Var)SimFolk.IDLE)));
	}

	public static Var hub(Var a)
	{
		return (a.kind==0?a.p+Vec2(0,a.r*0.36):a.plaza);
	}

	public Var _clear()
	{
		foreach(Var item in Iter(cast.values()))item.node_.queue_free();
		cast.clear();
		foreach(Var hen in Iter(hens))hen.node_.queue_free();
		hens.clear();
		wanted.clear();
		team=D();
		next_word=0.0;
		if(T(fire)){
			fire.queue_free();
			fire=Nil;
		}
		return default;
	}

	public Var _nearest_isle(Var p)
	{
		Var best=REACH[grade];
		Var found=-1;
		foreach(Var id in Iter(world.loaded)){
			Var a=world.islands[id];
			if(!T(a.has("folk"))||a.p.distance_squared_to(p)>90000.0)continue;
			Var gap=hub(a).distance_to(p);
			if(a.id==0)gap=minf(gap,SimStaff.at(a,-4.0,0.0).distance_to(p));
			// Die gezeigte Insel behält einen Vorsprung, damit die Auswahl am Rand nicht hin und her springt.
			if(id==isle)gap-=10.0;
			if(gap<best){
				best=gap;
				found=id;
			}
		}
		return toint(found);
	}

	public Var _time(Var dt,Var v)
	{
		dt=tofloat(dt);
		// Eigene Uhr zwischen den Lagen des Servers. Steht die Welt (Pause), stehen auch die Bewohner.
		if(v.age!=seen){
			seen=v.age;
			stale=0.0;
			age=(absf(age-v.age)>0.5?v.age:lerpf(age+dt,v.age,0.12));
		}
		else{
			stale+=dt;
			if(stale<0.16)age+=dt;
		}
		clock=fposmod(v.clock+age-v.age,SimBook.DAY);
		return default;
	}

	public Var update(Var dt,Var v,Var d,Var budget)
	{
		dt=tofloat(dt);budget=toint(budget);
		tick+=1;
		grade=clampi(grade,0,3);
		_time(dt,v);
		Var me=v.me_;
		if(tick%20==1||isle<0&&tick%5==0){
			Var next=_nearest_isle(me.p);
			if(next!=isle){
				_clear();
				isle=next;
			}
		}
		if(isle<0)return toint(budget);
		Var a=world.islands[isle];
		if(tick%12==1||T(wanted.is_empty()))_choose(a,me.p,d);
		foreach(Var i in Iter(cast.keys())){
			if(!In(i,wanted)){
				(cast[i].node_).queue_free();
				cast.erase(i);
			}
		}
		foreach(Var i2 in Iter(wanted)){
			Var person=team.get(i2,Nil);
			if(person==Nil)person=a.folk[i2];
			if(!T(cast.has(i2))){
				if(budget<=0)continue;
				budget-=1;
				cast[i2]=_make(person);
			}
			else{Var t=cast[i2];t.person_=person;}
			_move(dt,a,cast[i2],v,d);
		}
		if(a.kind!=0){
			_hens(dt,a,me);
			_flames(a);
		}
		return toint(budget);
	}

	// Die nächsten Bewohner bis zur Obergrenze der Grafikstufe. Wer schon zu sehen ist, behält einen kleinen Vorsprung.
	public Var _choose(Var a,Var p,Var d)
	{
		wanted=_closest(a,a.folk,p,LIMIT[grade]);
		team=D();
		if(a.id!=0||SimStaff.at(a,-4.0,0.0).distance_to(p)>REACH[grade]+30.0)return default;
		foreach(Var one in Iter(SimStaff.all(a,d,folk,who)))team[one.i]=one;
		wanted=wanted+_closest(a,team.values(),p,TEAM[grade]);
		return default;
	}

	Var _closest(Var a,Var crowd,Var p,Var most)
	{
		Var list=A();
		foreach(Var person in Iter(crowd)){
			Var spot=SimFolk.where(a,person,clock,age);
			if(T(spot[3])&&!T(cast.has(person.i)))continue;
			Var gap=spot[0].distance_to(p)-(T(cast.has(person.i))?((Var)5.0):((Var)0.0));
			if(gap<REACH[grade])list.append(A(gap,person.i));
		}
		list.sort_custom(Lam(_q6=>{Var x=Arg(_q6,0);Var y=Arg(_q6,1);return (Var)(x[0]<y[0]);}));
		return list.slice(0,most).map(Lam(_q9=>{Var x2=Arg(_q9,0);return x2[1];}));
	}

	public Var _make(Var person)
	{
		Var actor=(Var)ArtSailor.New();
		add_child(actor);
		actor.setup(studio,person.look_,A(-1,-1,-1),1);
		actor.scale_=Vector3.ONE*person.size_;
		actor.young=person.job==SimFolk.CHILD;
		{Var t1_=actor.mesh_instance;t1_.cast_shadow=(grade>=2?((Var)GeometryInstance3D.SHADOW_CASTING_SETTING_ON):((Var)GeometryInstance3D.SHADOW_CASTING_SETTING_OFF));}
		return D("node",actor,"person",person,"p",Vector2.INF,"yaw",0.0,"act",SimFolk.IDLE,"far",999.0,"hail",0.0,"rest",0.0,"words","","until",-1.0,"turn",-1,"day",-1,"wish",false,"favor",false,"tool","","hold",Nil);
	}

	public Var _move(Var dt,Var a,Var item,Var v,Var d)
	{
		dt=tofloat(dt);
		Var person=item.person_;
		Var node=item.node_;
		Var me=v.me_;
		Var spot=SimFolk.where(a,person,clock,age);
		node.visible=!T(spot[3]);
		if(T(spot[3])){
			item.p=Vector2.INF;
			item.words="";
			return default;
		}
		Var talking=person.i==busy;
		Var goal=spot[0];
		Var yaw=spot[1];
		Var act=spot[2];
		Var fresh=item.p==Vector2.INF||item.p.distance_squared_to(goal)>300.0;
		if(T(fresh)){
			item.p=goal;
			item.yaw=yaw;
		}
		if(T(talking)){
			goal=item.p;
			if(act!=SimFolk.SIT){
				yaw=SimBook.heading(item.p.direction_to(me.p));
				act=(item.until_>age?((Var)SimFolk.TALK):((Var)SimFolk.IDLE));
			}
		}
		else if(In(act,A(SimFolk.WALK,SimFolk.RUN)))goal=_dodge(a,goal,yaw,me.p);
		Var gap=item.p.distance_to(goal);
		if(gap>0.02){
			// Nach einem Gespräch holt die Figur ihren Weg wieder ein.
			Var step=item.p.move_toward(goal,dt*3.7);
			if(gap>0.35&&!In(act,A(SimFolk.WALK,SimFolk.RUN))){
				act=SimFolk.WALK;
				yaw=SimBook.heading(item.p.direction_to(goal));
			}
			item.p=step;
		}
		item.act=act;
		item.yaw=lerp_angle(item.yaw,yaw,1.0-exp(-dt*9.0));
		item.far=item.p.distance_to(me.p);
		node.position_=SimBook.vec(item.p,world.ground(item.p));
		{Var t2_=node.rotation;t2_.y=-item.yaw;node.rotation=t2_;}
		_react(dt,a,item,v,d);
		// Weit entfernte Figuren bewegen ihre Gelenke nur in jedem dritten Bild.
		if(item.far>38.0&&!T(fresh)){
			item.rest+=dt;
			if((tick+person.i)%3!=0)return default;
			dt=item.rest;
		}
		item.rest=0.0;
		node.carrying=T(spot[4])&&!T(talking);
		_equip(item,(T(node.carrying)?(T(person.has("trade"))?"load"+str(person["trade"]):((Var)"load")):_tool(person,act)));
		if(dt>0.0)node.pace=item.p.distance_to(item.get("trod",item.p))/dt/person.size_;
		item.trod=item.p;
		node.pose(dt,act,0.0,0,false);
		return default;
	}

	// Platz machen für den Spieler und für die drei Nachbarn an ihren Türen.
	public Var _dodge(Var a,Var p,Var yaw,Var player)
	{
		yaw=tofloat(yaw);
		Var dir=SimBook.fwd(yaw);
		Var side=dir.orthogonal();
		Var points=A(player);
		if(a.kind==0){
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				points.append(SimBook.doorstep(a,j));
			}
		}
		foreach(Var point in Iter(points)){
			Var diff=p-point;
			Var along=absf(diff.dot(dir));
			Var across=diff.dot(side);
			if(along<1.9&&absf(across)<1.1){
				Var lane=(absf(across)>0.05?signf(across):((Var)1.0));
				p+=side*lane*(1.1-absf(across))*(1.0-smoothstep(0.42,1.9,along));
			}
		}
		return p;
	}

	// Blickkontakt, Winken und kurze Zurufe.
	public Var _react(Var dt,Var a,Var item,Var v,Var d)
	{
		dt=tofloat(dt);
		Var me=v.me_;
		Var node=item.node_;
		Var person=item.person_;
		Var near=item.far<6.5&&me.deck==0;
		Var look=0.0;
		if(T(near)||person.i==busy){
			look=angle_difference(-item.yaw,-SimBook.heading(item.p.direction_to(me.p)));
			if(absf(look)>1.9)look=0.0;
		}
		node.gaze=lerpf(node.gaze,clampf(look,-1.05,1.05),1.0-exp(-dt*6.0));
		node.watch=move_toward(node.watch,(look!=0.0?((Var)1.0):((Var)0.0)),dt*3.0);
		item.hail=maxf(0.0,item.hail-dt);
		if(T(near)&&item.far<5.0&&age-item.get("met",-999.0)>70.0&&age>next_word){
			item.met=age;
			item.hail=1.8;
			next_word=age+(a.kind==0?((Var)6.5):((Var)2.8));
			_say(item,SimGossip.shout(person,clock,toint(age)),3.2);
		}
		else if(item.far<11.0&&me.state_==9)item.hail=0.8;
		node.hail=move_toward(node.hail,(item.hail>0.0&&!T(node.carrying)?((Var)1.0):((Var)0.0)),dt*5.0);
		// Wer niemanden trifft, redet auch einmal vor sich hin.
		Var turn=toint((age+person.i*3.7)/19.0);
		if(turn!=item.turn){
			item.turn=turn;
			if(item.far<16.0&&age>next_word+1.0&&item.until_<age&&hash(A(turn,person.i,isle))%4==0){
				next_word=age+3.0;
				_say(item,SimGossip.mutter(person,item.act,turn),3.6);
			}
		}
		if(item.until_<age)item.words="";
		Var day=SimGossip.today(age);
		if(person.i<SimFolk.NEIGHBOR&&item.day!=day){
			item.day=day;
			item.favor_=!T(SimGossip.wish(world,a,person,day).is_empty());
		}
		item.wish_=T(item.favor_)&&d.get("favors",D()).get(SimGossip.key(a.id,person.i),-1)!=day;
		return default;
	}

	public Var _say(Var item,Var text,Var span)
	{
		span=tofloat(span);
		item.words=text;
		item.until_=age+span;
		if(T(parley)&&T(is_instance_valid(parley))&&item.far<15.0){
			parley.voice.shout(item.person_,text,item.node_.global_position+Vec3(0,1.5*item.person_.size_,0));
		}
		return default;
	}

	// Der Gesprächspartner spricht: Hände und Kopf bewegen sich, solange der Satz dauert.
	public Var speak(Var i,Var span)
	{
		i=toint(i);span=tofloat(span);
		mouth=age+span;
		if(T(cast.has(i))){
			{Var t3_=cast[i];t3_.words="";}
			{Var t4_=cast[i];t4_.until_=mouth;}
		}
		return default;
	}

	public static Var _tool(Var person,Var act)
	{
		act=toint(act);
		{
			Var t5_=act;
			if(t5_==SimFolk.CHOP)return (person.job==SimFolk.CARPENTER?((Var)"hammer"):(person.job==SimFolk.MINER?((Var)"pick"):((Var)"axe")));
			else if(t5_==SimFolk.FISH)return (Var)("rod");
			else if(t5_==SimFolk.STRUM)return (Var)("lute");
		}
		return (Var)("");
	}

	public Var _equip(Var item,Var key)
	{
		if(item.tool==key)return default;
		item.tool=key;
		if(T(item.hold_)){
			item.hold_.queue_free();
			item.hold_=Nil;
		}
		if(key=="")return default;
		Var mount=(Var)new BoneAttachment3D();
		mount.bone_name_=((T(key.begins_with("load"))||key=="lute")?ArtSailor.CHEST:ArtSailor.LABELS[4]);
		item.node_.rig.add_child(mount);
		Var thing=ArtForge.render(mount,ArtFauna.cached(studio,"held/"+key,sfn(typeof(WorldVillagers),"_build").bind(key)),"Held",false);
		thing.position_=(T(key.begins_with("load"))?Vec3(0,0.13,-0.40):(key=="lute"?Vec3(0.02,0.02,-0.27):Vec3(0,-0.267,-0.043)));
		item.hold_=mount;
		return default;
	}

	public static Var _build(Var m,Var key)
	{
		{
			Var t6_=key;
			if(t6_=="axe"||t6_=="hammer"||t6_=="pick"){
				Var tip=Vec3(0,-0.60,-0.22);
				m.tube(-tip*0.28,tip,0.022,0.019,WOOD,6);
				Var ahead=Vec3(0,0.33,-0.94);
				if(key=="axe"){
					m.box(tip+ahead*0.05,Vec3(0.05,0.13,0.14),IRON.darkened(0.2));
					m.tri(tip+ahead*0.07+Vec3(0,0.04,0),tip+ahead*0.24+Vec3(0,0.14,0),tip+ahead*0.24-Vec3(0,0.12,0),IRON,Vector3.RIGHT);
					m.tri(tip+ahead*0.07+Vec3(0,0.04,0),tip+ahead*0.24+Vec3(0,0.14,0),tip+ahead*0.24-Vec3(0,0.12,0),IRON,Vector3.LEFT);
				}
				else if(key=="hammer")m.tube(tip-ahead*0.12,tip+ahead*0.12,0.055,0.055,IRON.darkened(0.25),8);
				else{
					m.tube(tip,tip+ahead*0.32-Vec3(0,0.07,0),0.035,0.008,IRON,6);
					m.tube(tip,tip-ahead*0.32-Vec3(0,0.07,0),0.035,0.008,IRON,6);
				}
			}
			else if(t6_=="rod"){
				Var tip2=Vec3(0,-1.60,-2.05);
				m.tube(-tip2*0.12,tip2*0.5,0.022,0.015,WOOD,6);
				m.tube(tip2*0.5,tip2,0.015,0.005,WOOD.lightened(0.2),5);
				Var drop=tip2+Vec3(0,-0.62,2.02)*1.05;
				m.tube(tip2,drop,0.004,0.004,Col("e8efe8"),3);
				m.ball(drop,Vector3.ONE*0.055,Col("e25130"),6,4);
			}
			else if(t6_=="lute"){
				m.ball(Vec3(0.08,0,0),Vec3(0.19,0.15,0.08),Col("b87538"),10,6);
				m.beam(Vec3(-0.08,0.02,-0.02),Vec3(-0.52,0.16,-0.04),0.05,WOOD);
				m.box(Vec3(-0.56,0.18,-0.04),Vec3(0.11,0.09,0.04),WOOD.darkened(0.2));
				m.cylinder(Vec3(0.06,0,-0.082),0.004,0.045,Col("2a1c14"),8);
			}
			else if(t6_=="load0"||t6_=="load5"){
				// Planken quer vor dem Bauch.
				for(int i=0;i<4;i++)m.box(Vec3(0.02*(i%2),-0.06+0.075*(i/2),-0.09+0.17*(i%2)),Vec3(1.35,0.055,0.15),Col("b98a52").darkened(0.06*i));
			}
			else if(t6_=="load1"){
				m.box(Vector3.ZERO,Vec3(0.46,0.22,0.32),WOOD);
				for(int i=0;i<7;i++)m.ball(Vec3(-0.15+0.1*(i%4),0.12+0.03*(i%2),-0.07+0.13*(i/4)),Vec3(0.085,0.07,0.085),A(Col("7a5a4a"),Col("5f5552"),Col("8c6547"))[i%3],6,4);
			}
			else if(t6_=="load2"){
				for(int i=0;i<3;i++)for(int j=0;j<10;j++){
					Var from=Vec3(0.19*cos(j*TAU/10),-0.07+0.075*i,0.19*sin(j*TAU/10)),to=Vec3(0.19*cos((j+1)*TAU/10),-0.07+0.075*i,0.19*sin((j+1)*TAU/10));
					m.tube(from,to,0.042,0.042,Col("b59a62"),6);
				}
			}
			else if(t6_=="load3"){
				for(int i=0;i<3;i++)m.tube(Vec3(-0.42,-0.03+0.17*(i/2),-0.09+0.18*(i%2)+0.09*(i/2)),Vec3(0.42,-0.03+0.17*(i/2),-0.09+0.18*(i%2)+0.09*(i/2)),0.09,0.09,Col("ddd0b2").darkened(0.05*i),10);
			}
			else if(t6_=="load4"){
				m.tube(Vec3(-0.24,0.02,0),Vec3(0,0.02,0),0.13,0.165,WOOD,12);
				m.tube(Vec3(0,0.02,0),Vec3(0.24,0.02,0),0.165,0.13,WOOD,12);
				foreach(double x in new[]{-0.15,0.15})m.tube(Vec3(x-0.02,0.02,0),Vec3(x+0.02,0.02,0),0.158,0.158,IRON.darkened(0.3),12);
			}
			else if(t6_=="load"){
				m.box(Vector3.ZERO,Vec3(0.44,0.24,0.30),Col("b98a52"));
				m.box(Vec3(0,0.125,0),Vec3(0.48,0.04,0.34),WOOD);
				for(long _i=0,_ie=5;_i<_ie;_i++){
					Var i=_i;
					m.ball(Vec3(-0.15+i*0.075,0.16+0.02*(i%2),0.05*(i%3-1)),Vec3(0.07,0.06,0.07),A(Col("d9a441"),Col("c65a35"),Col("7fa24c"))[i%3],6,4);
				}
			}
		}
		return default;
	}

	public static Var _hen(Var m)
	{
		Var body=Col("f3ead8");
		m.ball(Vec3(0,0.21,0),Vec3(0.11,0.11,0.16),body,8,5);
		m.tube(Vec3(0,0.25,-0.09),Vec3(0,0.39,-0.15),0.06,0.04,body,6);
		m.ball(Vec3(0,0.41,-0.16),Vec3(0.048,0.05,0.055),body,6,4);
		m.tube(Vec3(0,0.405,-0.2),Vec3(0,0.39,-0.27),0.02,0.0,Col("e9a13a"),4);
		m.ball(Vec3(0,0.465,-0.155),Vec3(0.014,0.035,0.045),Col("d23b2f"),5,3);
		m.tri(Vec3(-0.05,0.25,0.12),Vec3(0.05,0.25,0.12),Vec3(0,0.42,0.25),Col("8b5a34"),Vector3.UP);
		m.tri(Vec3(-0.05,0.25,0.12),Vec3(0.05,0.25,0.12),Vec3(0,0.42,0.25),Col("8b5a34"),Vector3.DOWN);
		foreach(Var side in Iter(A(-1,1))){
			m.ball(Vec3(side*0.095,0.22,0.02),Vec3(0.03,0.07,0.11),Col("d8c3a0"),6,4);
			m.tube(Vec3(side*0.045,0.12,0),Vec3(side*0.045,0.0,-0.01),0.011,0.011,Col("e9a13a"),4);
		}
		return default;
	}

	public Var _hens(Var dt,Var a,Var me)
	{
		dt=tofloat(dt);
		Var c=a.plaza;
		if(grade==0||c.distance_to(me.p)>46.0){
			foreach(Var _hen in Iter(hens)){
				Var hen=_hen;
				{Var t7_=hen.node_;t7_.visible=false;}
			}
			return default;
		}
		while(hens.size()<HENS){
			Var node=ArtForge.render(Me,ArtFauna.cached(studio,"hen",sfn(typeof(WorldVillagers),"_hen")),"Hen",false);
			Var start=c+Vector2.RIGHT.rotated(hens.size()*1.7+a.id)*6.4;
			node.scale_=Vector3.ONE*(0.92+0.09*(hens.size()%3));
			hens.append(D("node",node,"p",world.resolve(start,0.3),"goal",start,"yaw",0.0,"wait",tofloat(hens.size()),"t",hens.size()*1.3));
		}
		Var night=clock<330.0||clock>1290.0;
		foreach(Var _hen2 in Iter(hens)){
			Var hen2=_hen2;
			Var node2=hen2.node_;
			node2.visible=true;
			if(stale>0.16)continue;
			hen2.t+=dt;
			Var fear=hen2.p.distance_to(me.p);
			if(fear<2.4&&me.deck==0){
				Var away=me.p.direction_to(hen2.p).rotated(0.5*sin(hen2.t*3.0));
				hen2.goal=hen2.p+away*3.4;
				if(hen2.goal.distance_to(c)>15.0)hen2.goal=c+c.direction_to(hen2.goal).rotated(0.9)*9.0;
				hen2.wait_=0.0;
			}
			else if(hen2.wait_>0.0){
				if(!T(night))hen2.wait_-=dt;
			}
			else if(hen2.p.distance_to(hen2.goal)<0.15){
				hen2.wait_=randf_range(1.5,6.0);
				hen2.goal=c+Vector2.RIGHT.rotated(randf()*TAU)*randf_range(4.8,13.0);
			}
			Var walking=hen2.wait_<=0.0;
			Var speed=(fear<4.0?((Var)3.1):((Var)0.75));
			if(T(walking)){
				Var next=world.resolve(hen2.p.move_toward(hen2.goal,dt*speed),0.22);
				if(next.distance_to(hen2.p)<dt*speed*0.3||world.land(a,next)<0.25)hen2.goal=hen2.p;
				else {hen2.yaw=lerp_angle(hen2.yaw,SimBook.heading(hen2.p.direction_to(next)),1.0-exp(-dt*8.0));}
				hen2.p=next;
			}
			Var peck=(T(walking)||T(night)?((Var)0.0):0.75*maxf(0.0,sin(hen2.t*2.1))*absf(sin(hen2.t*9.0)));
			node2.position_=SimBook.vec(hen2.p,world.ground(hen2.p)+(T(walking)?0.025*absf(sin(hen2.t*speed*9.0)):(T(night)?((Var)(-0.09)):((Var)0.0))));
			node2.rotation=Vec3(-peck,-hen2.yaw,(T(walking)?0.09*sin(hen2.t*speed*9.0):((Var)0.0)));
		}
		return default;
	}

	public Var _flames(Var a)
	{
		if(!T(fire)){
			fire=(Var)new Node3D();
			add_child(fire);
			fire.position_=SimBook.vec(a.plaza,a.level_+0.1);
			for(long _i=0,_ie=4;_i<_ie;_i++){
				Var i=_i;
				Var tongue=WorldInterior.fire_card(studio);
				tongue.position_=(i<3?Vec3(cos(i*TAU/3.0)*0.2,0,sin(i*TAU/3.0)*0.2):Vec3(0,0.02,0));
				fire.add_child(tongue);
			}
			Var light=(Var)new OmniLight3D();
			light.name_="Glow";
			light.light_color=Col("ff9b4a");
			light.omni_range=13.0;
			light.omni_attenuation=1.1;
			light.position_=Vec3(0,1.35,0);
			fire.add_child(light);
		}
		for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var tongue2=fire.get_child(i2);
			Var beat=sin(age*(9.0+i2*1.7)+i2*2.1)*0.5+sin(age*(15.0+i2)+i2)*0.5;
			tongue2.scale_=Vec3((i2==3?((Var)0.95):((Var)0.66)),(i2==3?((Var)1.55):((Var)1.0))+0.10*beat,1.0);
		}
		Var light2=fire.get_child(4);
		light2.visible=grade>0&&dark>0.03;
		light2.light_energy=dark*(3.1+0.35*sin(age*11.0)+0.25*sin(age*17.3));
		return default;
	}
}
}
