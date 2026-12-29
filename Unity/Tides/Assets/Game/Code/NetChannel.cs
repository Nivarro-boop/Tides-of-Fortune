#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class NetChannel : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const long OFF=0;
	public const long SOLO=1;
	public const long HOST=2;
	public const long CLIENT=3;
	public const long DEDICATED=4;
	public static readonly Var AUTH_PREFIX="Tides-of-Fortune-v9/login/";
	public const double SNAP=1.0/20.0;
	public Var role;
	public Var online=false;
	public Var linked=false;
	public Var status="";
	public Var error="";
	public Var title="Bernsteinsee";
	public Var address="127.0.0.1";
	public Var port;
	public Var password="";
	public Var max_players;
	public Var who=0;
	public Var vault;
	public Var sea;
	public Var world;
	public Var host;
	public Var beacon;
	public Var lookout;
	public Var link;
	public Var peers=D();
	public Var crypto=(Var)new Crypto();
	public Var alias="";
	public Var appearance=A();
	public Var private_key;
	public Var view=D();
	public Var d=D();
	public Var meta=D();
	public Var info=D();
	public Var messages=A();
	public Var effects=A();
	public Var banned=A();
	public Var last_save=0;
	public Var stats;
	public Var paused=false;
	public Var started=false;
	public Var retries=0;
	public Var reconnect_at=0.0;
	public Var connected_at=0.0;
	public Var server_tick=0;
	public Var elapsed=0.0;
	public Var stats_due=1.0;
	public Var snapshot_due=0.0;
	public Var pulses_seen=0;
	public Var input_due=0.0;
	public Var refresh_due=0.0;
	public Var autosave_due=15.0;
	public Var sequence=0;
	public Var frame_time=0.0;
	public Var last_controls;
	public Var seq=1;
	public Var next_id=1;
	public Var info_version=0;
	public Var send_info=false;
	public Var srv_public=true;
	public Var copy_epoch=0;
	public Var latest_hello=0.0;
	public Var report_dirty=false;
	public Var manual_save=false;
	public Var retries_enabled=true;
	public Var bad_profiles=false;
	public Var training=false;

	public NetChannel()
	{
		role=OFF;
		port=SimBook.PORT;
		max_players=SimBook.LIMIT;
		stats=D("send",0,"receive",0,"ping",0,"peak",0,"sent_total",0,"recv_total",0,"frames",0);
		last_controls=PackB();
	}
	public static NetChannel New(){var o=new NetChannel();o._init();return o;}

	public Var _init()
	{
		return default;
	}

	public Var _load(Var slot,Var key,Var pvp)
	{
		key=toint(key);pvp=tobool(pvp);
		vault=(Var)NetVault.New(slot);
		bad_profiles=false;
		if(!T(vault.hold())){
			error=vault.last_error;
			bad_profiles=true;
			return tobool(false);
		}
		Var old=vault.read();
		if(!T(vault.last_error.is_empty())&&T(old.is_empty())){
			error=vault.last_error;
			bad_profiles=true;
			vault.release();
			return tobool(false);
		}
		sea=(Var)SimSea.New(old.get("seed",key));
		{Var t1_=sea.world;t1_.threaded=true;}
		world=sea.world;
		vault.restore(sea,old);
		sea.pvp=pvp;
		if(vault.last_error!="")messages.append(A("info",vault.last_error));
		return tobool(true);
	}

	public Var train(Var alias_name,Var look)=>train(alias_name,look,((Var)1));
	public Var train(Var alias_name,Var look,Var lesson)
	{
		lesson=toint(lesson);
		training=true;
		sea=(Var)SimSea.New(1877);
		sea.practice=true;
		sea.lesson=lesson;
		world=sea.world;
		role=SOLO;
		return _local(alias_name,look);
	}

	public Var solo(Var name,Var look)=>solo(name,look,((Var)"solo"),((Var)1877),((Var)false));
	public Var solo(Var name,Var look,Var slot)=>solo(name,look,slot,((Var)1877),((Var)false));
	public Var solo(Var name,Var look,Var slot,Var key)=>solo(name,look,slot,key,((Var)false));
	public Var solo(Var name,Var look,Var slot,Var key,Var relaxed)
	{
		key=toint(key);relaxed=tobool(relaxed);
		if(!T(_load(slot,key,false)))return tobool(false);
		if(!T(sea.profiles.is_empty())&&!T(sea.profiles.has("local"))){
			vault.release();
			error="Kein Einzelspieler-Profil in dieser Datei. Die Reise bleibt erhalten.";
			bad_profiles=true;
			return tobool(false);
		}
		role=SOLO;
		sea.relaxed=relaxed;
		return tobool(_local(name,look));
	}

	public Var _local(Var name,Var look)
	{
		who=1;
		alias=name;
		appearance=look;
		Var u=sea.join(who,"local",alias,appearance);
		if(T(u.is_empty())){
			bad_profiles=true;
			if(T(vault))vault.release();
			error="Profil ungültig.";
			return tobool(false);
		}
		if(T(training))sea.reset_drill(u);
		linked=true;
		started=true;
		meta=NetWire.public_data(sea);
		view=NetWire.local_state(sea,u);
		d=sea.profile(u);
		info=sea.manifest(u);
		info_version+=1;
		return tobool(true);
	}

	public Var serve(Var config)=>serve(config,((Var)false),((Var)""),A());
	public Var serve(Var config,Var local)=>serve(config,local,((Var)""),A());
	public Var serve(Var config,Var local,Var name)=>serve(config,local,name,A());
	public Var serve(Var config,Var local,Var name,Var look)
	{
		local=tobool(local);
		port=clampi(toint(config.get("port",SimBook.PORT)),1024,65534);
		password=config.get("password","");
		title=SimBook.clean(config.get("title","Bernsteinsee"),30);
		if(title=="")title="Bernsteinsee";
		max_players=clampi(config.get("max",32),1,SimBook.LIMIT);
		srv_public=config.get("listed",true);
		Var slot=config.get("slot",(T(local)?"host-"+str(port):"world-"+str(port)));
		if(!T(_load(slot,config.get("seed",1877),config.get("pvp",false))))return tobool(false);
		host=(Var)new ENetConnection();
		Var binding=config.get("bind","*");
		Var err=host.create_host_bound(binding,port,max_players+4,3);
		if(err!=K.OK){
			vault.release();
			error=((Var)("UDP-Port %d konnte nicht geöffnet werden."))%port;
			host=Nil;
			return tobool(false);
		}
		host.compress(ENetConnection.COMPRESS_RANGE_CODER);
		role=(T(local)?((Var)HOST):((Var)DEDICATED));
		if(T(srv_public)){
			beacon=(Var)new PacketPeerUDP();
			if(beacon.bind(port+1,binding)!=K.OK){
				beacon=Nil;
				print("LAN discovery port unavailable");
			}
			// Welten auf anderen Ports antworten zusätzlich auf dem festen Suchport.
			if(port!=SimBook.PORT){
				lookout=(Var)new PacketPeerUDP();
				if(lookout.bind(SimBook.PORT+1,binding)!=K.OK)lookout=Nil;
			}
		}
		Var banpath="user://saves/"+vault.slot+"-blocked.txt";
		banned.clear();
		if(T(FileAccess.file_exists(banpath))){
			foreach(Var line in Iter(FileAccess.get_file_as_string(banpath).split("\n",false))){
				Var entry=line.strip_edges().to_lower();
				if(entry!="")banned.append(entry);
			}
		}
		online=true;
		if(T(local)&&!T(_local(name,look))){
			close();
			return tobool(false);
		}
		print("TIDES HOST READY udp=",port," slots=",max_players," pvp=",sea.pvp," key=",world.world_seed);
		return tobool(true);
	}

	public Var connect_game(Var server,Var num,Var secret,Var name,Var look)=>connect_game(server,num,secret,name,look,((Var)"player"));
	public Var connect_game(Var server,Var num,Var secret,Var name,Var look,Var profile)
	{
		num=toint(num);
		address=server.strip_edges();
		port=clampi(num,1024,65534);
		password=secret;
		alias=name;
		appearance=look.duplicate();
		vault=(Var)NetVault.New(profile);
		private_key=vault.identity();
		if(private_key==Nil){
			error=vault.last_error;
			return tobool(false);
		}
		role=CLIENT;
		return tobool(_connect());
	}

	public Var _connect()
	{
		status="Verbindung zu "+address+" …";
		host=(Var)new ENetConnection();
		if(host.create_host(1,3)!=K.OK){
			error="Kein Netzwerk verfügbar.";
			host=Nil;
			return tobool(false);
		}
		host.compress(ENetConnection.COMPRESS_RANGE_CODER);
		link=host.connect_to_host(address,port,3,SimBook.VERSION);
		if(link==Nil){
			error="Die Serveradresse ist nicht erreichbar.";
			return tobool(false);
		}
		link.set_timeout(8,2100,7000);
		online=true;
		connected_at=elapsed;
		reconnect_at=0.0;
		server_tick=-1;
		linked=false;
		who=0;
		return tobool(true);
	}

	public Var _disconnect_client(Var reason,Var allow_retry)
	{
		allow_retry=tobool(allow_retry);
		link=Nil;
		if(T(host))host.destroy();
		host=Nil;
		linked=false;
		online=false;
		if(T(started)&&T(retries_enabled)&&T(allow_retry)&&retries<5){
			retries+=1;
			status=((Var)("Verbindung unterbrochen · Neuer Versuch %d / 5"))%retries;
			reconnect_at=elapsed+minf(6.0,retries*1.35);
		}
		else{
			error=reason;
			status="";
			reconnect_at=0.0;
		}
		return default;
	}

	public Var _remove(Var peer)
	{
		if(!T(peers.has(peer)))return default;
		Var id=peers[peer].id;
		if(id>0&&T(sea.players.has(id))){
			Var player=(sea.players[id].d).name_;
			sea.leave(id);
			sea.announce(player+" hat die See verlassen.");
			autosave_due=minf(autosave_due,1.0);
			send_info=true;
		}
		peers.erase(peer);
		return default;
	}

	public Var _reject(Var peer,Var msg)
	{
		_send(peer,A("no",msg));
		peer.peer_disconnect_later();
		_remove(peer);
		return default;
	}

	public Var _send(Var peer,Var data)
	{
		if(peer!=Nil&&T(peer.is_active()))peer.send(0,var_to_bytes(data),ENetPacketPeer.FLAG_RELIABLE);
		return default;
	}

	public Var _client_request(Var data)
	{
		if(link!=Nil&&T(link.is_active()))link.send(0,JSON.stringify(data).to_utf8_buffer(),ENetPacketPeer.FLAG_RELIABLE);
		return default;
	}

	public Var _challenge(Var peer)
	{
		Var nonce=crypto.generate_random_bytes(30).hex_encode();
		peers[peer]=D("nonce",nonce,"since",elapsed,"id",0,"budget",40.0,"inputs",260.0,"actions",18.0,"last",elapsed,"miss",0,"meta",0,"info",0,"ask",true,"refresh",0.0,"snapshot",0.0,"last_ctx",0);
		peer.set_timeout(10,2600,9000);
		if(sea.players.size()>=max_players)return _reject(peer,"Der Server ist voll.");
		if(peer.get_channels()<3)return _reject(peer,"Inkompatibler Client.");
		_send(peer,A("hello",SimBook.VERSION,nonce,password!="",title));
		return default;
	}

	public Var _login(Var peer,Var data)
	{
		Var state=peers[peer];
		if(data.size()!=7||data[0]!="login"||type_of(data[1])!=K.TYPE_STRING||type_of(data[2])!=K.TYPE_STRING||type_of(data[3])!=K.TYPE_STRING||type_of(data[4])!=K.TYPE_STRING||type_of(data[5])!=K.TYPE_ARRAY||type_of(data[6])!=K.TYPE_FLOAT){
			return _reject(peer,"Anmeldung unvollständig.");
		}
		if(sea.players.size()>=max_players)return _reject(peer,"Der Server ist voll.");
		if(data[6]!=SimBook.VERSION)return _reject(peer,"Serverversion passt nicht.");
		if(data[1].length()>700||data[2].length()>420||data[4].length()>40||data[5].size()!=8)return _reject(peer,"Anmeldung ungültig.");
		Var pub=(Var)new CryptoKey();
		if(pub.load_from_string(data[1],true)!=K.OK)return _reject(peer,"Profilschlüssel ungültig.");
		Var text=AUTH_PREFIX+state.nonce;
		if(password!=""&&(T(data[3].is_empty())||!T(crypto.constant_time_compare(crypto.hmac_digest(HashingContext.HASH_SHA256,password.to_utf8_buffer(),text.to_utf8_buffer()),Marshalls.base64_to_raw(data[3]))))){
			return _reject(peer,"Falsches Passwort.");
		}
		if(!T(crypto.verify(HashingContext.HASH_SHA256,text.sha256_buffer(),Marshalls.base64_to_raw(data[2]),pub))){
			return _reject(peer,"Identität konnte nicht bestätigt werden.");
		}
		Var uid=pub.save_to_string(true).sha256_text();
		if(In(uid,banned))return _reject(peer,"Zugang gesperrt.");
		Var look=A();
		foreach(Var value in Iter(data[5])){
			if(type_of(value)!=K.TYPE_FLOAT||value<0||value>12)return _reject(peer,"Ungültiges Aussehen.");
			look.append(toint(value));
		}
		if(!T(SimBook.allowed_look(look)))return _reject(peer,"Ungültiges Aussehen.");
		foreach(Var old in Iter(peers.keys())){
			Var other=peers[old].id;
			if(old!=peer&&In(other,sea.players)&&sea.players[other].uid==uid)_reject(old,"Dein Profil ist erneut verbunden.");
		}
		next_id=next_id%64000+1;
		while(In(next_id,sea.players))next_id=next_id%64000+1;
		Var u=sea.join(next_id,uid,data[4],look);
		if(T(u.is_empty()))return _reject(peer,"Profil konnte nicht geladen werden.");
		state.id=next_id;
		state.nonce="";
		Var p=sea.profile(u);
		Var details=NetWire.public_data(sea);
		_send(peer,A("welcome",next_id,world.world_seed,title,p,details,sea.manifest(u)));
		state.meta_=hash(details);
		sea.announce(u.d.name_+" ist an Bord.");
		send_info=true;
		print("JOIN id=",next_id," online=",sea.players.size());
		return default;
	}

	public Var _server_packet(Var peer,Var b,Var channel)
	{
		b=PackB(b);channel=toint(channel);
		if(!In(peer,peers))return default;
		Var st=peers[peer];
		Var gap=clampf(elapsed-st.last,0,1.0);
		// Nach einem Hänger des Servers kommen viele Eingaben auf einmal an. Sie haben ein eigenes Guthaben,
		// damit brave Gäste nicht hinausfliegen.
		Var steering=channel==1&&st.id>0&&b.size()==11;
		st.inputs=minf(260,st.inputs+gap*65)-(T(steering)?((Var)1):((Var)0));
		st.budget=minf(60,st.budget+gap*65)-(T(steering)&&st.inputs>=0?((Var)0):((Var)1));
		st.actions=minf(22,st.actions+gap*10);
		st.last=elapsed;
		if(st.budget<0||b.size()>2160){
			st.miss+=1;
			if(st.miss>10)_reject(peer,"Anfragelimit überschritten.");
			return default;
		}
		if(channel==1&&st.id>0){
			if(b.size()==11&&b[0]==77&&b.decode_u32(6)>st.get("last_seq",-1)){
				st.last_seq=b.decode_u32(6);
				sea.set_input(st.id,Vec2(b.decode_s8(1),b.decode_s8(2))/127.0,b.decode_s16(3)/10000.0,b[5],(b[10]&1)!=0,NetWire.pitch_of(b));
			}
			return default;
		}
		if(channel!=0||st.actions<1.0)return default;
		st.actions-=1.0;
		Var parser=(Var)new JSON();
		if(parser.parse(b.get_string_from_utf8())!=K.OK||type_of(parser.data)!=K.TYPE_ARRAY)return default;
		Var data=parser.data;
		if(st.id==0)return _login(peer,data);
		if(data.size()!=4||type_of(data[0])!=K.TYPE_STRING||type_of(data[1])!=K.TYPE_FLOAT||type_of(data[2])!=K.TYPE_FLOAT||type_of(data[3])!=K.TYPE_STRING){
			return default;
		}
		if(absf(data[1])>10000000||absf(data[2])>10000000)return default;
		if(data[0]=="info")st.ask_=true;
		else{
			sea.command(st.id,data[0],toint(data[1]),toint(data[2]),data[3]);
			st.ask_=true;
			if(In(data[0],A("invite","offer","guild_invite","join","guild_join","block","leave","decline","deal")))send_info=true;
		}
		return default;
	}

	/// <summary>Hat eine Nachricht des Servers die Form, die ihr Name verspricht? Der Gruß und die Absage prüfen sich selbst.</summary>
	static bool Whole(Var data)
	{
		var kind=data[0];
		if(type_of(kind)!=K.TYPE_STRING)return false;
		string s=kind.Str;
		if(s=="welcome")return data.size()==7&&type_of(data[3])==K.TYPE_STRING&&type_of(data[4])==K.TYPE_DICTIONARY&&type_of(data[5])==K.TYPE_DICTIONARY&&type_of(data[6])==K.TYPE_DICTIONARY;
		if(s=="profile"||s=="meta"||s=="info")return data.size()==2&&type_of(data[1])==K.TYPE_DICTIONARY;
		if(s=="messages"||s=="effects")return data.size()==2&&type_of(data[1])==K.TYPE_ARRAY;
		return true;
	}

	public Var _remote_packet(Var pkt,Var channel)
	{
		pkt=PackB(pkt);channel=toint(channel);
		if(T(pkt.is_empty())||pkt.size()>300000)return default;
		if(channel==1&&who!=0){
			Var frame=NetWire.unpack(pkt,who);
			if(T(frame.is_empty())||frame.tick_<=server_tick)return default;
			frame_time=elapsed;
			view=frame;
			server_tick=frame.tick_;
			linked=true;
			started=true;
			status="";
			retries=0;
			latest_hello=elapsed;
			return default;
		}
		if(channel==1)return default;
		Var data=bytes_to_var(pkt);
		if(type_of(data)!=K.TYPE_ARRAY||T(data.is_empty())||!Whole(data))return default;
		{
			Var t2_=data[0];
			if(t2_=="hello"){
				if(data.size()!=5||data[1]!=SimBook.VERSION||type_of(data[2])!=K.TYPE_STRING||data[2].length()!=60){
					return _disconnect_client("Serverversion passt nicht.",false);
				}
				Var text=AUTH_PREFIX+data[2];
				Var proof=crypto.sign(HashingContext.HASH_SHA256,text.sha256_buffer(),private_key);
				Var hmac=(password!=""?crypto.hmac_digest(HashingContext.HASH_SHA256,password.to_utf8_buffer(),text.to_utf8_buffer()):PackB());
				if(T(proof.is_empty()))return _disconnect_client("Profilschlüssel nicht verfügbar.",false);
				Var encoded=(!T(hmac.is_empty())?Marshalls.raw_to_base64(hmac):((Var)""));
				_client_request(A("login",private_key.save_to_string(true),Marshalls.raw_to_base64(proof),encoded,alias,appearance,SimBook.VERSION));
				status="Profil wird bestätigt …";
			}
			else if(t2_=="welcome"){
				if(data.size()!=7||type_of(data[1])!=K.TYPE_INT||type_of(data[2])!=K.TYPE_INT)return default;
				who=data[1];
				if(world==Nil||world.world_seed!=data[2])world=(Var)SimChart.New(data[2]);
				title=data[3];
				d=data[4];
				meta=data[5];
				info=data[6];
				info_version+=1;
				status="Welt wird synchronisiert …";
			}
			else if(t2_=="no"){
				if(data.size()>1)_disconnect_client(str(data[1]),false);
			}
			else if(t2_=="profile"){
				d=data[1];
				info_version+=1;
			}
			else if(t2_=="meta")meta=data[1];
			else if(t2_=="info"){
				info=data[1];
				info_version+=1;
			}
			else if(t2_=="messages")messages.append_array(data[1]);
			else if(t2_=="effects")effects.append_array(data[1]);
		}
		return default;
	}

	public Var poll()
	{
		if(!T(host))return default;
		for(long _i=0,_ie=550;_i<_ie;_i++){
			Var i=_i;
			Var ev=host.service(0);
			Var @event=ev[0];
			if(@event==ENetConnection.EVENT_NONE)break;
			if(@event==ENetConnection.EVENT_ERROR){
				if(role==CLIENT)_disconnect_client("Netzwerkfehler.",true);
				break;
			}
			Var peer=ev[1];
			if(@event==ENetConnection.EVENT_CONNECT){
				if(role!=CLIENT)_challenge(peer);
			}
			else if(@event==ENetConnection.EVENT_DISCONNECT){
				if(role==CLIENT){
					_disconnect_client("Verbindung zum Server verloren.",true);
					break;
				}
				_remove(peer);
			}
			else if(@event==ENetConnection.EVENT_RECEIVE){
				Var b=peer.get_packet();
				if(role!=CLIENT)_server_packet(peer,b,ev[3]);
				else {_remote_packet(b,ev[3]);}
			}
			if(host==Nil)break;
		}
		foreach(Var radio in Iter(A(beacon,lookout))){
			if(radio==Nil)continue;
			foreach(Var i2 in Iter(mini(12,radio.get_available_packet_count()))){
				Var probe=radio.get_packet();
				if(probe.size()!=9||probe.get_string_from_ascii()!="TIDES?009")continue;
				radio.set_dest_address(radio.get_packet_ip(),radio.get_packet_port());
				radio.put_packet(JSON.stringify(A("TIDES",SimBook.VERSION,title,port,sea.players.size(),max_players,password!="",sea.pvp)).to_utf8_buffer());
			}
		}
		return default;
	}

	public Var _distribute()
	{
		Var @public=NetWire.public_data(sea);
		Var signature=hash(@public);
		foreach(Var peer in Iter(peers.keys())){
			Var st=peers[peer];
			if(st.id==0){
				if(elapsed-st.since>9.0)_reject(peer,"Zeitüberschreitung bei der Anmeldung.");
				continue;
			}
			if(!T(peer.is_active()))continue;
			Var u=sea.players[st.id];
			if(st.meta_!=signature){
				_send(peer,A("meta",@public));
				st.meta_=signature;
			}
			if(In(st.id,sea.dirty)){
				_send(peer,A("profile",sea.profile(u)));
				st.ask_=true;
			}
			if(T(st.ask_)||T(send_info)||st.refresh_<=elapsed){
				Var detail=sea.manifest(u);
				Var ver=hash(detail);
				if(ver!=st.info){
					_send(peer,A("info",detail));
					st.info=ver;
				}
				st.ask_=false;
				st.refresh_=elapsed+1.6;
			}
			if(T(sea.notices.has(st.id))){
				_send(peer,A("messages",sea.notices[st.id]));
				sea.notices.erase(st.id);
			}
			if(!T(sea.pulses.is_empty())){
				Var fx=A();
				foreach(Var p in Iter(sea.pulses)){
					if(u.p.distance_squared_to(p[1])<120*120)fx.append(p);
				}
				if(!T(fx.is_empty()))peer.send(2,var_to_bytes(A("effects",fx)),0);
			}
			Var frame=NetWire.pack(NetWire.local_state(sea,u));
			peer.send(1,frame,ENetPacketPeer.FLAG_UNRELIABLE_FRAGMENT);
		}
		if(T(host))host.flush();
		send_info=false;
		return default;
	}

	public Var _home()
	{
		if(who==0||!In(who,sea.players))return default;
		Var u=sea.players[who];
		view=NetWire.local_state(sea,u);
		if(In(who,sea.dirty)||refresh_due<=elapsed||T(send_info)){
			d=sea.profile(u);
			info=sea.manifest(u);
			meta=NetWire.public_data(sea);
			refresh_due=elapsed+0.65;
			info_version+=1;
		}
		if(T(sea.notices.has(who))){
			messages.append_array(sea.notices[who]);
			sea.notices.erase(who);
		}
		// Als Gastgeber leert erst der nächste Versand die Liste: jeden Effekt nur einmal übernehmen.
		for(long _i=L(pulses_seen),_ie=L(sea.pulses.size());_i<_ie;_i++){
			Var i=_i;
			if(u.p.distance_squared_to(sea.pulses[i][1])<120*120)effects.append(sea.pulses[i]);
		}
		pulses_seen=sea.pulses.size();
		return default;
	}

	public Var input(Var dir,Var aim,Var mask)=>input(dir,aim,mask,((Var)false),((Var)(-1.0)));
	public Var input(Var dir,Var aim,Var mask,Var look)=>input(dir,aim,mask,look,((Var)(-1.0)));
	public Var input(Var dir,Var aim,Var mask,Var look,Var pitch)
	{
		aim=tofloat(aim);mask=toint(mask);look=tobool(look);pitch=tofloat(pitch);
		if(!T(linked))return default;
		if(role==CLIENT){
			sequence+=1;
			Var b=NetWire.controls(dir,aim,mask,sequence,look,pitch);
			if(input_due<=elapsed||last_controls.size()==0||((b[5]!=last_controls[5]||b[10]!=last_controls[10])&&input_due-elapsed<0.043)){
				input_due=elapsed+0.0495;
				last_controls=b;
				if(link!=Nil&&T(link.is_active()))link.send(1,b,0);
			}
		}
		else if(sea!=Nil)sea.set_input(who,dir,aim,mask,look,pitch);
		return default;
	}

	public Var @do(Var op)=>@do(op,((Var)0),((Var)0),((Var)""));
	public Var @do(Var op,Var a)=>@do(op,a,((Var)0),((Var)""));
	public Var @do(Var op,Var a,Var b)=>@do(op,a,b,((Var)""));
	public Var @do(Var op,Var a,Var b,Var s)
	{
		a=toint(a);b=toint(b);
		if(!T(linked))return default;
		if(role==CLIENT)_client_request(A(op,a,b,s));
		else if(sea!=Nil){
			sea.command(who,op,a,b,s);
			refresh_due=0.0;
			send_info=true;
		}
		return default;
	}

	public Var update(Var dt)
	{
		dt=tofloat(dt);
		if(role==OFF)return default;
		elapsed+=dt;
		if(host!=Nil)poll();
		if(role==CLIENT){
			if(T(linked)&&!T(view.is_empty()))_predict(dt);
			if(reconnect_at>0&&elapsed>=reconnect_at)_connect();
			else if(T(online)&&!T(linked)&&elapsed-connected_at>12.0)_disconnect_client("Server antwortet nicht.",true);
			else if(T(linked)&&elapsed-latest_hello>7.5)_disconnect_client("Server antwortet nicht.",true);
		}
		else if(sea!=Nil){
			if(!T(paused)||role!=SOLO)sea.update(dt);
			else if(In(who,sea.players)){
				// Im Menü ruht die Welt. Kauen und Zimmern gehen weiter, sonst wirkt jeder zweite Klick nicht.
				Var own=sea.players[who];
				own.eat=maxf(0.0,own.eat-dt);
				own.repair=maxf(0.0,own.repair-dt);
			}
			Var flush=elapsed>=snapshot_due;
			if(role!=DEDICATED)_home();
			if(T(flush)&&role!=SOLO){
				_distribute();
				snapshot_due=elapsed+SNAP-0.00001;
			}
			if(T(flush)||role==SOLO){
				sea.dirty.clear();
				sea.pulses.clear();
				pulses_seen=0;
				if(role==SOLO)send_info=false;
			}
			autosave_due-=dt;
			if(autosave_due<=0&&!T(sea.profiles.is_empty())){
				save();
				autosave_due=20.0;
			}
			if(!T(sea.complaints.is_empty()))vault.reports(sea);
		}
		if(T(host)&&elapsed>=stats_due){
			stats_due=elapsed+0.99999;
			stats.send_=toint(host.pop_statistic(ENetConnection.HOST_TOTAL_SENT_DATA));
			stats.receive=toint(host.pop_statistic(ENetConnection.HOST_TOTAL_RECEIVED_DATA));
			stats.peak=maxi(stats.peak,stats.send_);
			stats.sent_total+=stats.send_;
			stats.recv_total+=stats.receive;
			stats.frames_+=1;
			if(T(link)&&T(link.is_active()))stats.ping=toint(link.get_statistic(ENetPacketPeer.PEER_ROUND_TRIP_TIME));
		}
		if(messages.size()>120)messages=messages.slice(-100);
		if(effects.size()>300)effects=effects.slice(-120);
		return default;
	}

	public Var save()
	{
		if(T(training))return tobool(false);
		if(role==CLIENT||role==OFF||sea==Nil||T(bad_profiles))return tobool(false);
		if(!T(vault.save(sea))){
			messages.append(A("hurt","Speichern fehlgeschlagen · Freien Speicher prüfen"));
			push_error("Checkpoint failed");
			return tobool(false);
		}
		last_save=Time.get_ticks_msec();
		return tobool(true);
	}

	public Var close()=>Finish(true);

	public Var Finish(bool saveFirst)
	{
		if(saveFirst&&In(role,A(SOLO,HOST,DEDICATED))&&sea!=Nil)save();
		if(vault!=Nil&&role!=CLIENT)vault.release();
		if(link!=Nil&&T(link.is_active()))link.peer_disconnect_now();
		if(host!=Nil){
			if(role!=CLIENT){
				foreach(Var peer in Iter(peers)){
					if(T(peer.is_active()))peer.peer_disconnect_now();
				}
			}
			host.destroy();
		}
		if(T(beacon))beacon.close();
		if(T(lookout))lookout.close();
		lookout=Nil;
		peers.clear();
		host=Nil;
		link=Nil;
		beacon=Nil;
		sea=Nil;
		linked=false;
		online=false;
		started=false;
		role=OFF;
		who=0;
		return default;
	}

	// Short extrapolation only, replaced by each newer authoritative frame.
	public Var _predict(Var dt)
	{
		dt=tofloat(dt);
		if(elapsed-frame_time>0.14)return default;
		foreach(Var _ship in Iter(view.ships.values())){
			Var ship=_ship;
			Var old=ship.p;
			Var turn=ship.rig.omega*dt;
			ship.p+=ship.rig.vel*dt;
			ship.yaw+=turn;
			foreach(Var _person in Iter(view.players.values())){
				Var person=_person;
				if(person.deck==ship.id){
					person.p=ship.p+((person.p-old)).rotated(turn);
					if(T(person.helm_))person.yaw=ship.yaw;
				}
			}
		}
		return default;
	}
}
}
