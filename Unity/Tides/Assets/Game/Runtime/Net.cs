using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace TidesRuntime
{
static class Sock
{
	public static Socket Open(AddressFamily family, EndPoint at, bool shared)
	{
		var s = new Socket(family, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, ReceiveBufferSize = 1 << 20, SendBufferSize = 1 << 20 };
		// Windows reports a closed remote port as an error of the next read; not wanted here.
		try { s.IOControl(unchecked((int)0x9800000C), new byte[] { 0, 0, 0, 0 }, null); } catch (Exception) { }
		s.Bind(at);
		return s;
	}
	public static IPAddress Bind(string a) => a == "*" || a == "" ? IPAddress.Any : IPAddress.TryParse(a, out var ip) ? ip : IPAddress.Any;
	public static IPAddress Resolve(string host)
	{
		host = host.Trim();
		if (IPAddress.TryParse(host.Trim('[', ']'), out var ip)) return ip;
		try
		{
			var all = Dns.GetHostAddresses(host);
			foreach (var a in all) if (a.AddressFamily == AddressFamily.InterNetwork) return a;
			return all.Length > 0 ? all[0] : null;
		}
		catch (Exception) { return null; }
	}
}

/// <summary>Plain datagrams for the search in the local network.</summary>
public sealed class PacketPeerUDP : RefCounted
{
	Socket s;
	readonly Queue<(byte[], IPEndPoint)> got = new Queue<(byte[], IPEndPoint)>();
	IPEndPoint to, from;
	bool broadcast;
	static readonly byte[] room = new byte[65536];
	public Var bind(Var port) => bind(port, "*");
	public Var bind(Var port, Var address)
	{
		try { s = Sock.Open(AddressFamily.InterNetwork, new IPEndPoint(Sock.Bind(address.Str), (int)port.I), false); s.EnableBroadcast = broadcast; return 0; }
		catch (SocketException) { s = null; return 22; }
	}
	void Need() { if (s == null) { s = Sock.Open(AddressFamily.InterNetwork, new IPEndPoint(IPAddress.Any, 0), false); s.EnableBroadcast = broadcast; } }
	void Pull()
	{
		if (s == null) return;
		for (int i = 0; i < 256; i++)
		{
			try
			{
				if (s.Available <= 0) return;
				EndPoint e = new IPEndPoint(IPAddress.Any, 0);
				int n = s.ReceiveFrom(room, ref e);
				var b = new byte[n];
				Array.Copy(room, b, n);
				got.Enqueue((b, (IPEndPoint)e));
			}
			catch (SocketException) { return; }
		}
	}
	public Var is_bound() => s != null;
	public Var get_local_port() => s == null ? 0 : ((IPEndPoint)s.LocalEndPoint).Port;
	public Var set_broadcast_enabled(Var v) { broadcast = v.Ok; if (s != null) s.EnableBroadcast = broadcast; return default; }
	public Var set_dest_address(Var host, Var port) { var a = Sock.Resolve(host.Str); if (a == null) return 1; to = new IPEndPoint(a, (int)port.I); return 0; }
	public Var put_packet(Var b) { try { Need(); var l = (ListB)b.O_; s.SendTo(l.a, 0, l.Count, SocketFlags.None, to); return 0; } catch (Exception) { return 1; } }
	public Var get_available_packet_count() { Pull(); return got.Count; }
	public Var get_packet() { Pull(); if (got.Count == 0) return new ListB(); var p = got.Dequeue(); from = p.Item2; return new ListB(p.Item1); }
	public Var get_packet_ip() => from == null ? "" : from.Address.ToString();
	public Var get_packet_port() => from == null ? 0 : from.Port;
	public Var close() { s?.Close(); s = null; got.Clear(); return default; }
}

/// <summary>One end of a connection: ordered reliable packets and quick unreliable ones over UDP.</summary>
public sealed class ENetPacketPeer : RefCounted
{
	public const long FLAG_RELIABLE = 1, FLAG_UNSEQUENCED = 2, FLAG_UNRELIABLE_FRAGMENT = 8, PEER_PACKET_LOSS = 1, PEER_ROUND_TRIP_TIME = 3,
		STATE_DISCONNECTED = 0, STATE_CONNECTING = 1, STATE_CONNECTED = 5, STATE_DISCONNECTING = 7;
	internal ENetConnection host;
	internal IPEndPoint at;
	internal uint mine, theirs;
	internal long state;
	internal int channels;
	internal uint data;
	internal long born, heard, lastPing;
	internal bool leaving;
	long limit = 32, shortest = 5000, longest = 30000;
	/// <summary>Packets kept while an earlier one is missing, and the most pieces of one message (about 1 MB).</summary>
	internal const int AHEAD = 2048, MOST = 1024;
	double rtt = 120, spread = 40;

	sealed class Out { public ushort id; public byte channel; public ushort part, parts; public byte[] b; public int from, n; public long first, last; public int tries; }
	readonly Queue<Out> waiting = new Queue<Out>();
	readonly List<Out> flying = new List<Out>();
	ushort nextId, expected;
	readonly Dictionary<ushort, (byte channel, ushort part, ushort parts, byte[] b)> early = new Dictionary<ushort, (byte, ushort, ushort, byte[])>();
	readonly List<byte[]> pile = new List<byte[]>();
	readonly ushort[] sent = new ushort[256];
	readonly ushort[] seen = new ushort[256];
	readonly bool[] begun = new bool[256];
	sealed class Half { public ushort id; public byte[][] parts; public int have; }
	readonly Half[] halves = new Half[256];
	internal byte[] packet;

	public Var is_active() => state == STATE_CONNECTED;
	public Var get_state() => state;
	public Var get_channels() => channels;
	public Var get_packet() { var b = packet ?? new byte[0]; packet = null; return new ListB(b); }
	public Var get_remote_address() => at.Address.ToString();
	public Var get_remote_port() => at.Port;
	public Var set_timeout(Var n, Var lo, Var hi) { limit = n.I; shortest = lo.I; longest = hi.I; return default; }
	public Var get_statistic(Var k) => k.I == PEER_ROUND_TRIP_TIME ? rtt : 0.0;

	public Var send(Var channel, Var bytes, Var flags)
	{
		if (state != STATE_CONNECTED || leaving) return 1;
		var l = (ListB)bytes.O_;
		var b = new byte[l.Count];
		Array.Copy(l.a, b, b.Length);
		int parts = Math.Max(1, (b.Length + ENetConnection.PIECE - 1) / ENetConnection.PIECE);
		if ((flags.I & FLAG_RELIABLE) != 0)
		{
			for (int i = 0; i < parts; i++)
			{
				int from = i * ENetConnection.PIECE;
				waiting.Enqueue(new Out { id = nextId++, channel = (byte)channel.I, part = (ushort)i, parts = (ushort)parts, b = b, from = from, n = Math.Min(ENetConnection.PIECE, b.Length - from) });
			}
			Pump(host.Now);
		}
		else
		{
			int c = (int)channel.I;
			ushort id = ++sent[c];
			for (int i = 0; i < parts; i++)
			{
				int from = i * ENetConnection.PIECE, n = Math.Min(ENetConnection.PIECE, b.Length - from);
				host.Room(this, n + 10);
				var w = host.w;
				w.U8(7); w.U8((byte)c); w.U16(id); w.U16((ushort)i); w.U16((ushort)parts); w.U16((ushort)n); w.Bytes(b, from, n);
			}
		}
		return 0;
	}

	internal void Pump(long now)
	{
		while (waiting.Count > 0 && flying.Count < 128)
		{
			var o = waiting.Dequeue();
			o.first = o.last = now;
			flying.Add(o);
			Put(o);
		}
	}
	void Put(Out o)
	{
		host.Room(this, o.n + 10);
		var w = host.w;
		w.U8(6); w.U16(o.id); w.U8(o.channel); w.U16(o.part); w.U16(o.parts); w.U16((ushort)o.n); w.Bytes(o.b, o.from, o.n);
	}

	/// <summary>Repeats what was not confirmed. False when the other side is gone.</summary>
	internal bool Tick(long now)
	{
		if (state == STATE_CONNECTED && flying.Count == 0 && waiting.Count == 0 && now - lastPing > 400)
		{
			lastPing = now;
			waiting.Enqueue(new Out { id = nextId++, channel = 255, parts = 1, b = new byte[0] });
		}
		Pump(now);
		double wait = Math.Max(60, rtt + 4 * spread);
		foreach (var o in flying)
		{
			long age = now - o.first;
			if (age > longest || age > shortest && o.tries > limit) return false;
			if (now - o.last < wait * (1 << Math.Min(o.tries, 3))) continue;
			o.tries++;
			o.last = now;
			Put(o);
		}
		return true;
	}
	internal bool Idle => flying.Count == 0 && waiting.Count == 0;

	internal void Ack(ushort id, uint stamp, long now)
	{
		int i = flying.FindIndex(o => o.id == id);
		if (i < 0) return;
		flying.RemoveAt(i);
		double sample = Math.Max(0, (uint)now - stamp);
		if (sample > 60000) return;
		spread += (Math.Abs(sample - rtt) - spread) * 0.25;
		rtt += (sample - rtt) * 0.125;
		Pump(now);
	}
	/// <summary>Takes a packet. False when it is too far ahead to be kept: then it must not be confirmed, so the sender repeats it.</summary>
	internal bool Reliable(ushort id, byte channel, ushort part, ushort parts, byte[] b)
	{
		short ahead = (short)(id - expected);
		if (ahead > AHEAD) return false;
		if (ahead < 0 || early.ContainsKey(id)) return true;
		early[id] = (channel, part, parts, b);
		while (early.TryGetValue(expected, out var e))
		{
			early.Remove(expected++);
			if (e.channel == 255) continue;
			if (e.part == 0) pile.Clear();
			// Pieces without a beginning and endless messages are left out, the ones after them still arrive.
			if (e.part != pile.Count || e.parts > MOST) { pile.Clear(); continue; }
			pile.Add(e.b);
			if (e.part + 1 < e.parts) continue;
			host.Deliver(this, Join(pile), e.channel);
			pile.Clear();
		}
		return true;
	}
	static byte[] Join(IList<byte[]> p)
	{
		if (p.Count == 1) return p[0];
		int n = 0;
		foreach (var b in p) n += b.Length;
		var r = new byte[n];
		n = 0;
		foreach (var b in p) { Buffer.BlockCopy(b, 0, r, n, b.Length); n += b.Length; }
		return r;
	}
	internal void Quick(byte channel, ushort id, ushort part, ushort parts, byte[] b)
	{
		if (channel >= channels || begun[channel] && (short)(id - seen[channel]) <= 0) return;
		if (parts > 1)
		{
			var h = halves[channel];
			if (h == null || h.id != id)
			{
				if (h != null && (short)(id - h.id) < 0) return;
				if (parts > 512) return;
				h = halves[channel] = new Half { id = id, parts = new byte[parts][] };
			}
			if (part >= h.parts.Length || h.parts[part] != null) return;
			h.parts[part] = b;
			if (++h.have < h.parts.Length) return;
			b = Join(h.parts);
			halves[channel] = null;
		}
		begun[channel] = true;
		seen[channel] = id;
		host.Deliver(this, b, channel);
	}

	public Var peer_disconnect_now() { host?.Bye(this); state = STATE_DISCONNECTED; return default; }
	public Var peer_disconnect_later() { leaving = true; return default; }
	public Var peer_disconnect() => peer_disconnect_later();
	public Var reset() { state = STATE_DISCONNECTED; return default; }
}

public sealed class ENetConnection : RefCounted
{
	public const long EVENT_ERROR = -1, EVENT_NONE = 0, EVENT_CONNECT = 1, EVENT_DISCONNECT = 2, EVENT_RECEIVE = 3, HOST_TOTAL_SENT_DATA = 0, HOST_TOTAL_SENT_PACKETS = 1,
		HOST_TOTAL_RECEIVED_DATA = 2, HOST_TOTAL_RECEIVED_PACKETS = 3, COMPRESS_NONE = 0, COMPRESS_RANGE_CODER = 1;
	internal const int PIECE = 1100, LIMIT = 1200;
	const ushort MAGIC = 0x4F54;

	internal sealed class Writer
	{
		public readonly byte[] b = new byte[2048];
		public int n;
		public void U8(byte v) => b[n++] = v;
		public void U16(ushort v) { b[n++] = (byte)v; b[n++] = (byte)(v >> 8); }
		public void U32(uint v) { U16((ushort)v); U16((ushort)(v >> 16)); }
		public void Bytes(byte[] s, int from, int c) { Buffer.BlockCopy(s, from, b, n, c); n += c; }
	}
	internal readonly Writer w = new Writer();
	ENetPacketPeer target;
	Socket s;
	readonly Stopwatch clock = Stopwatch.StartNew();
	internal long Now => clock.ElapsedMilliseconds;
	readonly Dictionary<IPEndPoint, ENetPacketPeer> peers = new Dictionary<IPEndPoint, ENetPacketPeer>();
	readonly Queue<(long kind, ENetPacketPeer peer, byte[] b, int channel)> events = new Queue<(long, ENetPacketPeer, byte[], int)>();
	readonly byte[] room = new byte[65536];
	int limit = 32, channels = 1;
	bool open;
	long sentData, sentCount, gotData, gotCount;
	static readonly Random dice = new Random(Guid.NewGuid().GetHashCode());

	public Var create_host_bound(Var address, Var port, Var max, Var count)
	{
		try { s = Sock.Open(AddressFamily.InterNetwork, new IPEndPoint(Sock.Bind(address.Str), (int)port.I), false); }
		catch (SocketException) { return 20; }
		limit = (int)max.I; channels = (int)count.I; open = true;
		return 0;
	}
	public Var create_host() => create_host(32, 1);
	public Var create_host(Var max, Var count) { limit = (int)max.I; channels = (int)count.I; return 0; }
	public Var compress(Var mode) => default;
	public Var get_local_port() => s == null ? 0 : ((IPEndPoint)s.LocalEndPoint).Port;

	public Var connect_to_host(Var address, Var port, Var count, Var data)
	{
		var ip = Sock.Resolve(address.Str);
		if (ip == null) return default;
		try { if (s == null) s = Sock.Open(ip.AddressFamily, new IPEndPoint(ip.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0), false); }
		catch (SocketException) { return default; }
		var p = new ENetPacketPeer { host = this, at = new IPEndPoint(ip, (int)port.I), state = ENetPacketPeer.STATE_CONNECTING, channels = (int)count.I, data = (uint)data.I, mine = Fresh(), born = Now, heard = Now };
		peers[p.at] = p;
		Knock(p);
		return p;
	}
	static uint Fresh() { uint v; do v = (uint)dice.Next() ^ (uint)dice.Next() << 16; while (v == 0); return v; }
	void Knock(ENetPacketPeer p) { p.lastPing = Now; Room(p, 10); w.U8(1); w.U32(p.mine); w.U8((byte)p.channels); w.U32(p.data); Send(); }

	/// <summary>Makes room for a command to this peer, sending what does not fit.</summary>
	internal void Room(ENetPacketPeer p, int n)
	{
		if (target != p || w.n + n > LIMIT) Send();
		if (w.n > 0) return;
		target = p;
		w.U16(MAGIC);
		w.U32(p.theirs);
		w.U32((uint)Now);
	}
	void Send()
	{
		if (w.n > 10 && s != null)
		{
			try { s.SendTo(w.b, 0, w.n, SocketFlags.None, target.at); sentData += w.n; sentCount++; }
			catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { }
		}
		w.n = 0;
		target = null;
	}
	internal void Deliver(ENetPacketPeer p, byte[] b, int channel) => events.Enqueue((EVENT_RECEIVE, p, b, channel));
	internal void Bye(ENetPacketPeer p)
	{
		if (p.state == ENetPacketPeer.STATE_DISCONNECTED) return;
		for (int i = 0; i < 2; i++) { Room(p, 1); w.U8(5); Send(); }
		peers.Remove(p.at);
	}

	void Read()
	{
		if (s == null) return;
		long now = Now;
		for (int turn = 0; turn < 4096; turn++)
		{
			int n;
			EndPoint e = new IPEndPoint(s.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0);
			try { if (s.Available <= 0) return; n = s.ReceiveFrom(room, ref e); }
			catch (Exception x) when (x is SocketException || x is ObjectDisposedException) { return; }
			if (n < 11 || (room[0] | room[1] << 8) != MAGIC) continue;
			gotData += n;
			gotCount++;
			var at = (IPEndPoint)e;
			uint key = BitConverter.ToUInt32(room, 2), stamp = BitConverter.ToUInt32(room, 6);
			peers.TryGetValue(at, out var p);
			int i = 10;
			while (i < n)
			{
				int kind = room[i++];
				if (kind == 1)
				{
					if (i + 9 > n) break;
					uint theirs = BitConverter.ToUInt32(room, i);
					int count = room[i + 4];
					uint data = BitConverter.ToUInt32(room, i + 5);
					i += 9;
					if (!open) break;
					if (p != null && p.theirs != theirs) { peers.Remove(at); Leave(p); p = null; }
					if (p == null)
					{
						if (peers.Count >= limit) break;
						p = new ENetPacketPeer { host = this, at = at, state = ENetPacketPeer.STATE_CONNECTED, channels = Math.Min(count, channels), theirs = theirs, mine = Fresh(), data = data, born = now, heard = now, lastPing = now };
						peers[at] = p;
						events.Enqueue((EVENT_CONNECT, p, null, (int)data));
					}
					Room(p, 6); w.U8(2); w.U32(p.mine); w.U8((byte)p.channels);
					break;
				}
				if (p == null || key != p.mine) break;
				// If the first welcome was lost, reliable game messages can arrive
				// before the connection is ready. Let the server retry them after
				// the next welcome instead of acknowledging messages we cannot answer.
				if (p.state == ENetPacketPeer.STATE_CONNECTING && kind != 2 && kind != 5) break;
				p.heard = now;
				if (kind == 2)
				{
					if (i + 5 > n) break;
					if (p.state == ENetPacketPeer.STATE_CONNECTING)
					{
						p.theirs = BitConverter.ToUInt32(room, i);
						p.channels = room[i + 4];
						p.state = ENetPacketPeer.STATE_CONNECTED;
						events.Enqueue((EVENT_CONNECT, p, null, 0));
					}
					i += 5;
				}
				else if (kind == 3) { if (i + 6 > n) break; p.Ack(BitConverter.ToUInt16(room, i), BitConverter.ToUInt32(room, i + 2), now); i += 6; }
				else if (kind == 5) { peers.Remove(at); Leave(p); break; }
				else if (kind == 6)
				{
					if (i + 9 > n) break;
					ushort id = BitConverter.ToUInt16(room, i), part = BitConverter.ToUInt16(room, i + 3), parts = BitConverter.ToUInt16(room, i + 5), size = BitConverter.ToUInt16(room, i + 7);
					byte channel = room[i + 2];
					i += 9;
					if (i + size > n) break;
					var b = new byte[size];
					Buffer.BlockCopy(room, i, b, 0, size);
					i += size;
					if (p.Reliable(id, channel, part, parts, b)) { Room(p, 7); w.U8(3); w.U16(id); w.U32(stamp); }
				}
				else if (kind == 7)
				{
					if (i + 9 > n) break;
					byte channel = room[i];
					ushort id = BitConverter.ToUInt16(room, i + 1), part = BitConverter.ToUInt16(room, i + 3), parts = BitConverter.ToUInt16(room, i + 5), size = BitConverter.ToUInt16(room, i + 7);
					i += 9;
					if (i + size > n) break;
					var b = new byte[size];
					Buffer.BlockCopy(room, i, b, 0, size);
					i += size;
					p.Quick(channel, id, part, parts, b);
				}
				else break;
			}
		}
	}
	void Leave(ENetPacketPeer p)
	{
		if (p.state == ENetPacketPeer.STATE_DISCONNECTED) return;
		p.state = ENetPacketPeer.STATE_DISCONNECTED;
		events.Enqueue((EVENT_DISCONNECT, p, null, 0));
	}
	readonly List<ENetPacketPeer> round = new List<ENetPacketPeer>();
	void Work()
	{
		Read();
		long now = Now;
		round.Clear();
		round.AddRange(peers.Values);
		foreach (var p in round)
		{
			if (p.state == ENetPacketPeer.STATE_CONNECTING)
			{
				if (now - p.born > 7000) { peers.Remove(p.at); Leave(p); }
				else if (now - p.lastPing > 250) Knock(p);
				continue;
			}
			if (!p.Tick(now)) { Bye(p); Leave(p); continue; }
			if (p.leaving && (p.Idle || now - p.heard > 3000)) { Bye(p); Leave(p); }
		}
		Send();
	}
	public Var service() => service(0);
	public Var service(Var wait)
	{
		if (events.Count == 0) Work();
		if (events.Count == 0) return G.A(EVENT_NONE, default, 0, 0);
		var e = events.Dequeue();
		if (e.b != null) e.peer.packet = e.b;
		return G.A(e.kind, e.peer, e.kind == EVENT_CONNECT ? e.channel : 0, e.channel);
	}
	public Var flush() { Send(); return default; }
	public Var get_peers() { var a = new Arr(); foreach (var p in peers.Values) a.Add(p); return a; }
	public Var pop_statistic(Var k)
	{
		long v;
		switch (k.I)
		{
			case HOST_TOTAL_SENT_DATA: v = sentData; sentData = 0; break;
			case HOST_TOTAL_SENT_PACKETS: v = sentCount; sentCount = 0; break;
			case HOST_TOTAL_RECEIVED_DATA: v = gotData; gotData = 0; break;
			default: v = gotCount; gotCount = 0; break;
		}
		return (double)v;
	}
	public Var destroy()
	{
		Send();
		if (s != null) s.Close();
		s = null;
		foreach (var p in peers.Values) p.state = ENetPacketPeer.STATE_DISCONNECTED;
		peers.Clear();
		events.Clear();
		return default;
	}
}
}
