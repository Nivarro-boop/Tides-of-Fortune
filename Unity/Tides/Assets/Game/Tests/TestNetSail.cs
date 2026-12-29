#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Netzwerkprobe Segeln: ein dedizierter Server und drei Clients im selben Prozess, verbunden über einen UDP-Störproxy mit 100 ms Verzögerung je Richtung (≈ 200 ms Umlaufzeit) und 2 % Paketverlust je Richtung. Prüft Rudergabe, Doppelbelegung, Figur auf fahrendem Deck, Verbindungsabbruch und spätes Beitreten. Start: python Unity/Tools/Test.py net_sail [-- --delay=0.1 --loss=0.02 --port=28240]</summary>
public sealed class TestNetSail : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(2,2,1,1,3,3,1,1);
	public Var proxy;
	public Var server;
	public Var c=A();
	public Var t=0.0;
	public Var fails=0;
	public Var stage=0;
	public Var mark=0.0;
	public Var log_lines=A();
	public Var deck_dev;
	public Var deck_jitter=0.0;
	public Var deck_ref;
	public Var last_local;
	public Var slot="";
	public Var traffic=A();
	public Var cut_key="";

	public TestNetSail()
	{
		hooks|=Hook.physics_process;
		proxy=(Var)TestNetSail_Proxy.New();
		server=(Var)NetChannel.New();
		deck_dev=A(0.0,0.0);
		deck_ref=Vector2.INF;
		last_local=Vector2.INF;
	}
	public static TestNetSail New()=>new TestNetSail();

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public override Var _initialize()
	{
		Engine.max_fps=60;
		Var args=NetServer.arguments();
		Var port=toint(args.get("port","28240"));
		slot="netqa-sail-"+str(Time.get_unix_time_from_system()).replace(".","");
		if(!T(server.serve(D("port",port,"password","seawind","slot",slot,"listed",false,"bind","127.0.0.1","pvp",false,"seed",1877)))){
			print("FAIL server: ",server.error_);
			quit(1);
			return default;
		}
		if(!T(proxy.start(port+5,port,tofloat(args.get("delay","0.1")),tofloat(args.get("loss","0.02"))))){
			print("FAIL proxy bind");
			quit(1);
			return default;
		}
		print(((Var)("Proxy %d → %d · Verzögerung %.0f ms je Richtung · Verlust %.1f %%"))%A(port+5,port,proxy.delay_*1000.0,proxy.loss*100.0));
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			c.append((Var)NetChannel.New());
		}
		c[0].connect_game("127.0.0.1",port+5,"seawind","QA Kapitän",LOOK,"qa-sail-1");
		return default;
	}

	public Var me(Var i)
	{
		i=toint(i);
		return server.sea.players.get(c[i].who,D());
	}

	public override Var _physics_process(Var dt)
	{
		dt=tofloat(dt);
		t+=dt;
		if(stage<=1){
			for(int i=0;i<=(int)stage.I;i++){
				if(c[i].error_!=""){
					check("Verbindung von Spieler "+str(i+1),false,c[i].error_);
					stage=8;
					break;
				}
			}
		}
		proxy.poll(t);
		server.update(dt);
		proxy.poll(t);
		foreach(Var ch in Iter(c)){
			if(ch.role==NetChannel.CLIENT){
				ch.update(dt);
				ch.messages.clear();
				ch.effects.clear();
			}
		}
		Var sea=server.sea;
		{
			Var t1_=stage;
			if(t1_==0){
				if(T(c[0].linked)&&!T(me(0).is_empty())){
					Var u=me(0);
					{Var t2_=u.d;t2_.build_=SimBook.BUILT;}
					{Var t3_=u.d;t3_.hull_=3;}
					sea.spawn_boat(u,0);
					Var ship=sea.fleet[u.id];
					ship.anchor=false;
					ship.yaw=PI;
					sea.board(u,u.id,false);
					c[1].connect_game("127.0.0.1",proxy.listen_.get_local_port(),"seawind","QA Maat",LOOK,"qa-sail-2");
					stage=1;
				}
			}
			else if(t1_==1){
				if(T(c[1].linked)&&!T(me(1).is_empty())&&T(((c[0].view_).ships).has(c[0].who))){
					Var u2=me(1);
					{Var t4_=u2.d;t4_.build_=SimBook.BUILT;}
					u2.crew_=c[0].who;
					{Var t5_=me(0);t5_.crew_=c[0].who;}
					sea.board(u2,c[0].who,false);
					c[0].@do("helm");
					stage=2;
					mark=t;
				}
			}
			else if(t1_==2){
				Var ship2=sea.fleet[c[0].who];
				if(ship2.pilot==c[0].who&&(((c[0].view_).ships)[c[0].who]).pilot==c[0].who&&t-mark>0.5){
					c[1].@do("helm");
					stage=3;
					mark=t;
				}
				else if(t-mark>6.0){
					check("Rad übernehmen über das Netz",false,((Var)("pilot=%d"))%ship2.pilot);
					stage=3;
					mark=t;
				}
			}
			else if(t1_==3){
				if(t-mark>2.0){
					Var ship3=sea.fleet[c[0].who];
					check("Rad übernehmen über das Netz",ship3.pilot==c[0].who&&(((c[1].view_).ships)[c[0].who]).pilot==c[0].who&&T(((c[0].view_).me_).helm_),((Var)("Server pilot=%d, Client 2 sieht %d"))%A(ship3.pilot,(((c[1].view_).ships)[c[0].who]).pilot));
					check("Keine Doppelbelegung: zweiter Spieler bleibt an Deck",!T(me(1).helm_)&&me(1).deck==c[0].who&&!T(((c[1].view_).me_).helm_),((Var)("Spieler 2 helm=%s deck=%d"))%A(me(1).helm_,me(1).deck));
					stage=4;
					mark=t;
				}
			}
			else if(t1_==4){
				// Kapitän setzt Segel und steuert 12 s; Maat steht ohne Eingabe an Deck.
				Var tt=t-mark;
				Var dir=(tt<2.2?Vec2(0,-1):(tt>4.0&&tt<4.8?Vec2(1,0):Vector2.ZERO));
				c[0].input(dir,0.0,0);
				c[1].input(Vector2.ZERO,0.0,0);
				_deck_probe(tt);
				if(tt>=12.0){
					Var ship4=sea.fleet[c[0].who];
					Var moved=ship4.body.vel.length();
					check("Schiff segelt unter Kommando des Kapitäns",ship4.sail_>0&&moved>0.3,((Var)("Segel %d, %.2f m/s"))%A(ship4.sail_,moved));
					check("Figur auf fahrendem Deck bei 100 ms/2 %: ohne Rutschen und Zittern",deck_dev[1]<0.3&&deck_jitter<0.12,((Var)("max Abweichung %.3f m (Client 2) · %.3f m (Client 1) · max Sprung je Bild %.3f m"))%A(deck_dev[1],deck_dev[0],deck_jitter));
					c[0].@do("helm");
					stage=5;
					mark=t;
				}
			}
			else if(t1_==5){
				c[0].input(Vector2.ZERO,0.0,0);
				if(t-mark>1.2&&t-mark<1.25)c[1].@do("helm");
				if(t-mark>1.3)c[1].input(Vec2(-1,0),0.0,0);
				if(t-mark>=4.5){
					Var ship5=sea.fleet[c[0].who];
					check("Rudergabe zwischen zwei Clients",ship5.pilot==c[1].who&&(((c[0].view_).ships)[c[0].who]).pilot==c[1].who&&T(((c[1].view_).me_).helm_)&&!T(((c[0].view_).me_).helm_),((Var)("Server pilot=%d"))%ship5.pilot);
					check("Neuer Rudergänger steuert",ship5.body.order<(-0.05),((Var)("Ruder-Soll %.2f rad"))%ship5.body.order);
					cut_key=(T(c[1].host)?proxy.key_for((c[1].host).get_local_port()):((Var)""));
					{Var t6_=proxy.blocked;t6_[cut_key]=true;}
					stage=6;
					mark=t;
				}
			}
			else if(t1_==6){
				Var ship6=sea.fleet[c[0].who];
				if(ship6.pilot==0||t-mark>16.0){
					check("Verbindungsabbruch gibt das Ruder frei, Schiff fährt weiter",ship6.pilot==0&&ship6.body.vel.length()>0.05,((Var)("nach %.1f s, %.2f m/s"))%A(t-mark,ship6.body.vel.length()));
					c[2].connect_game("127.0.0.1",proxy.listen_.get_local_port(),"seawind","QA Nachzügler",LOOK,"qa-sail-3");
					stage=7;
					mark=t;
				}
			}
			else if(t1_==7){
				if(T(c[2].linked)&&T((c[2].view_).has("ships"))&&T(((c[2].view_).ships).has(c[0].who))&&t-mark>2.0){
					Var ship7=sea.fleet[c[0].who];
					Var seen=((c[2].view_).ships)[c[0].who];
					Var trim=0.0;
					for(long _j=0,_je=4;_j<_je;_j++){
						Var j=_j;
						trim=maxf(trim,absf(seen.rig.trim[j]-ship7.body.trim[j]));
					}
					Var gap=seen.p.distance_to(ship7.p);
					Var ok=seen.sail_==ship7.sail_&&seen.pilot==ship7.pilot&&seen.anchor==ship7.anchor&&absf(seen.rig.rudder-ship7.body.rudder)<0.05&&trim<0.05&&gap<2.5&&absf((c[2].view_).age-sea.age)<0.6;
					check("Spätes Beitreten: Segel, Ruder, Trimm, Anker, Wetterzeit synchron",ok,((Var)("Segel %d/%d · Ruder Δ%.3f · Trimm Δ%.3f · Position Δ%.2f m · Zeit Δ%.2f s"))%A(seen.sail_,ship7.sail_,absf(seen.rig.rudder-ship7.body.rudder),trim,gap,absf((c[2].view_).age-sea.age)));
					stage=8;
				}
				else if(t-mark>15.0){
					check("Spätes Beitreten",false,"keine Verbindung");
					stage=8;
				}
			}
			else if(t1_==8){
				Var avg=0.0;
				foreach(Var v in Iter(traffic))avg+=v/maxf(1.0,traffic.size());
				print(((Var)("Server sendet im Mittel %.1f kB/s an bis zu 2 Clients (ein bemanntes Schiff), Proxy: %d Pakete zugestellt, %d verworfen"))%A(avg/1000.0,proxy.sent,proxy.dropped));
				foreach(Var ch2 in Iter(c))ch2.close();
				server.close();
				_cleanup();
				print(((Var)("NET SAIL %s  errors=%d"))%A((fails==0?((Var)"PASS"):((Var)"FAIL")),fails));
				quit(fails);
				return tobool(true);
			}
		}
		if(server.stats.frames_>0&&toint(t*60)%60==0&&In(stage,A(4,5)))traffic.append(server.stats.send_);
		if(t>120.0){
			print("FAIL Zeitüberschreitung in Phase ",stage);
			fails+=1;
			stage=8;
		}
		return tobool(false);
	}

	public Var _deck_probe(Var tt)
	{
		tt=tofloat(tt);
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			Var v=c[i].view_;
			Var ship_id=c[0].who;
			Var mate=c[1].who;
			if(!T(v.ships.has(ship_id))||!T(v.players.has(mate)))continue;
			Var ship=v.ships[ship_id];
			Var local=((v.players[mate].p-ship.p)).rotated(-ship.yaw);
			if(tt<1.0){
				if(i==1)deck_ref=local;
				continue;
			}
			if(i==1){
				if(last_local!=Vector2.INF)deck_jitter=maxf(deck_jitter,local.distance_to(last_local));
				last_local=local;
			}
			deck_dev[i]=maxf(deck_dev[i],local.distance_to(deck_ref));
		}
		return default;
	}

	public Var _cleanup()
	{
		Var dir=DirAccess.open("user://saves");
		if(dir==Nil)return default;
		foreach(Var name in Iter(dir.get_files())){
			if(T(name.begins_with(slot))||T(name.begins_with("qa-sail-")))dir.remove(name);
		}
		return default;
	}
}

public sealed class TestNetSail_Proxy : RefCounted
{
	public Var listen=(Var)new PacketPeerUDP();
	public Var target=0;
	public Var delay=0.1;
	public Var loss=0.02;
	public Var rng=(Var)new RandomNumberGenerator();
	public Var ups=D();
	public Var queue=A();
	public Var blocked=D();
	public Var sent=0;
	public Var dropped=0;

	public TestNetSail_Proxy()
	{
	}
	public static TestNetSail_Proxy New()=>new TestNetSail_Proxy();

	public Var start(Var port,Var server,Var wait,Var lose)
	{
		port=toint(port);server=toint(server);wait=tofloat(wait);lose=tofloat(lose);
		target=server;
		delay=wait;
		loss=lose;
		rng.seed=20261219;
		return tobool(listen.bind(port,"127.0.0.1")==K.OK);
	}

	bool lostWelcome;
	public Var _push(Var now,Var up,Var key,Var data)
	{
		now=tofloat(now);up=tobool(up);data=PackB(data);
		// In addition to random loss, simulate losing the first server reply.
		if(!T(up)&&!lostWelcome){
			lostWelcome=true;
			dropped+=1;
			return default;
		}
		if(T(blocked.has(key))||rng.randf()<loss){
			dropped+=1;
			return default;
		}
		queue.append(A(now+delay,up,key,data));
		return default;
	}

	public Var poll(Var now)
	{
		now=tofloat(now);
		while(listen.get_available_packet_count()>0){
			Var data=listen.get_packet();
			Var key=listen.get_packet_ip()+":"+str(listen.get_packet_port());
			if(!T(ups.has(key))){
				Var peer=(Var)new PacketPeerUDP();
				peer.bind(0,"127.0.0.1");
				peer.set_dest_address("127.0.0.1",target);
				ups[key]=D("peer",peer,"ip",listen.get_packet_ip(),"port",listen.get_packet_port());
			}
			_push(now,true,key,data);
		}
		foreach(Var key2 in Iter(ups)){
			Var peer2=ups[key2].peer;
			while(peer2.get_available_packet_count()>0)_push(now,false,key2,peer2.get_packet());
		}
		while(!T(queue.is_empty())&&queue[0][0]<=now){
			Var item=queue.pop_front();
			Var link=ups[item[2]];
			sent+=1;
			if(T(item[1]))link.peer.put_packet(item[3]);
			else{
				listen.set_dest_address(link.ip,link.port);
				listen.put_packet(item[3]);
			}
		}
		return default;
	}

	// Alle Pakete eines Clients verwerfen (Kabel gezogen).
	public Var cut(Var port)
	{
		port=toint(port);
		foreach(Var key in Iter(ups)){
			if((ups[key].peer).get_local_port()==port||T(key.ends_with(":"+str(port))))blocked[key]=true;
		}
		return default;
	}

	public Var key_for(Var local_port)
	{
		local_port=toint(local_port);
		foreach(Var key in Iter(ups)){
			if(toint(key.get_slice(":",1))==local_port)return key;
		}
		return (Var)("");
	}
}
}
