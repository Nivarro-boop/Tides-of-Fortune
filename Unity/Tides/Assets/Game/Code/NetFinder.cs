#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class NetFinder : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public Var socket;
	public Var servers=A();
	public Var dirty=false;
	public Var wait_until=0;
	public Var error="";
	public Var loading=false;

	public NetFinder()
	{
	}
	public static NetFinder New()=>new NetFinder();

	public Var refresh(Var saved)
	{
		close();
		error="";
		dirty=true;
		servers.clear();
		socket=(Var)new PacketPeerUDP();
		if(socket.bind(0)!=K.OK){
			error="Netzwerksuche nicht verfügbar.";
			socket=Nil;
			return default;
		}
		socket.set_broadcast_enabled(true);
		// Weitere Welten auf einem Rechner liegen meist auf den nächsten Ports.
		for(long _i=0,_ie=8;_i<_ie;_i++){
			Var i=_i;
			probe("255.255.255.255",SimBook.PORT+i);
			probe("127.0.0.1",SimBook.PORT+i);
		}
		foreach(Var entry in Iter(saved)){
			if(type_of(entry)==K.TYPE_ARRAY&&entry.size()==2)probe(entry[0],entry[1]);
		}
		loading=true;
		wait_until=Time.get_ticks_msec()+1900;
		return default;
	}

	public Var probe(Var address,Var port)
	{
		port=toint(port);
		if(socket==Nil||T(address.is_empty())||port<1024||port>65534)return default;
		if(socket.set_dest_address(address,port+1)==K.OK)socket.put_packet(((Var)("TIDES?009")).to_ascii_buffer());
		return default;
	}

	public Var poll()
	{
		if(socket==Nil)return default;
		foreach(Var i in Iter(mini(32,socket.get_available_packet_count()))){
			Var b=socket.get_packet();
			if(b.size()>220)continue;
			Var parse=(Var)new JSON();
			if(parse.parse(b.get_string_from_utf8())!=K.OK)continue;
			Var data=parse.data;
			if(type_of(data)!=K.TYPE_ARRAY||data.size()!=8||data[0]!="TIDES"||data[1]!=SimBook.VERSION)continue;
			Var ip=socket.get_packet_ip();
			if(type_of(data[2])!=K.TYPE_STRING||type_of(data[3])!=K.TYPE_FLOAT||type_of(data[4])!=K.TYPE_FLOAT||type_of(data[5])!=K.TYPE_FLOAT)continue;
			Var n=toint(data[3]);
			if(n<1024||n>65534||!In(socket.get_packet_port(),A(n+1,SimBook.PORT+1)))continue;
			Var seen=false;
			foreach(Var row in Iter(servers)){
				if(row.ip==ip&&row.port==n)seen=true;
			}
			if(T(seen)||servers.size()>40)continue;
			servers.append(D("ip",ip,"name",SimBook.clean(data[2],30),"port",n,"current",toint(data[4]),"max",toint(data[5]),"private",data[6]==((Var)true),"pvp",data[7]==((Var)true)));
			dirty=true;
		}
		if(Time.get_ticks_msec()>wait_until){
			close();
			dirty=true;
		}
		return default;
	}

	public Var close()
	{
		if(T(socket))socket.close();
		socket=Nil;
		loading=false;
		return default;
	}
}
}
