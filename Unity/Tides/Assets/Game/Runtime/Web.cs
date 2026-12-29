using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace TidesRuntime
{
/// <summary>Plain HTTP connection that is asked for news every frame.</summary>
public class HTTPClient : RefCounted
{
	public const long STATUS_DISCONNECTED = 0, STATUS_RESOLVING = 1, STATUS_CANT_RESOLVE = 2, STATUS_CONNECTING = 3, STATUS_CANT_CONNECT = 4, STATUS_CONNECTED = 5, STATUS_REQUESTING = 6, STATUS_BODY = 7, STATUS_CONNECTION_ERROR = 8, STATUS_TLS_HANDSHAKE_ERROR = 9,
		METHOD_GET = 0, METHOD_HEAD = 1, METHOD_POST = 2, METHOD_PUT = 3, METHOD_DELETE = 4;
	static readonly string[] verbs = { "GET", "HEAD", "POST", "PUT", "DELETE" };
	Socket s;
	SocketAsyncEventArgs dial;
	volatile SocketAsyncEventArgs arrived;
	string host = "";
	int port;
	long status;
	readonly List<byte> raw = new List<byte>();
	readonly Queue<byte[]> ready = new Queue<byte[]>();
	bool head, chunked, ended;
	long left = -1;
	int code;
	public Var blocking_mode_enabled = false;
	/// <summary>The first socket of a program takes 0.3 s in Mono. Made in the background at the start, no picture has to wait for it.</summary>
	public static void Prime() => Task.Run(() => { try { new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp).Close(); } catch (Exception) { } });
	public Var connect_to_host(Var h, Var p)
	{
		close();
		host = h.Str; port = (int)p.I;
		try
		{
			if (!IPAddress.TryParse(host, out var a)) a = Dns.GetHostAddresses(host)[0];
			s = new Socket(a.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { Blocking = false, NoDelay = true };
			status = STATUS_CONNECTING;
			// Connect would throw to say "not yet".
			var way = new SocketAsyncEventArgs { RemoteEndPoint = new IPEndPoint(a, port) };
			dial = way;
			way.Completed += (o, e) => { arrived = e; };
			if (!s.ConnectAsync(way)) arrived = way;
			return 0;
		}
		catch (Exception) { status = STATUS_CANT_CONNECT; return 1; }
	}
	public Var get_status() => status;
	public Var has_response() => code > 0;
	public Var get_response_code() => code;
	public Var close() { try { s?.Close(); } catch (Exception) { } s = null; status = 0; raw.Clear(); ready.Clear(); head = chunked = ended = false; left = -1; code = 0; return default; }
	public Var request(Var method, Var path, Var headers) => request(method, path, headers, "");
	public Var request(Var method, Var path, Var headers, Var body)
	{
		if (status != STATUS_CONNECTED) return 1;
		var b = Encoding.UTF8.GetBytes(body.Str);
		var t = new StringBuilder(verbs[method.I]).Append(' ').Append(path.Str).Append(" HTTP/1.1\r\nHost: ").Append(host).Append(':').Append(port).Append("\r\n");
		foreach (var l in new Walk(headers)) t.Append(l.Str).Append("\r\n");
		if (b.Length > 0) t.Append("Content-Length: ").Append(b.Length).Append("\r\n");
		t.Append("Accept: */*\r\n\r\n");
		var h = Encoding.UTF8.GetBytes(t.ToString());
		try
		{
			s.Blocking = true; s.SendTimeout = 2000;
			s.Send(h);
			if (b.Length > 0) s.Send(b);
			s.Blocking = false;
		}
		catch (Exception) { status = STATUS_CONNECTION_ERROR; return 1; }
		head = false; ended = false; chunked = false; left = -1; code = 0; raw.Clear(); ready.Clear();
		status = STATUS_REQUESTING;
		return 0;
	}
	public Var poll()
	{
		if (s == null) return 0;
		try
		{
			if (status == STATUS_CONNECTING)
			{
				if (arrived != dial) return 0;
				if (arrived.SocketError != SocketError.Success) { status = STATUS_CANT_CONNECT; return 1; }
				s.Blocking = false; status = STATUS_CONNECTED;
				return 0;
			}
			if (status != STATUS_REQUESTING && status != STATUS_BODY) return 0;
			var buf = new byte[16384];
			while (s.Poll(0, SelectMode.SelectRead))
			{
				int n = s.Receive(buf);
				if (n <= 0) { ended = true; if (left < 0 && !chunked) left = raw.Count; break; }
				for (int i = 0; i < n; i++) raw.Add(buf[i]);
				if (raw.Count > 1 << 20) break;
			}
			Read();
			if (ended && status == STATUS_REQUESTING) status = STATUS_CONNECTION_ERROR;
		}
		catch (SocketException) { status = status == STATUS_CONNECTING ? STATUS_CANT_CONNECT : STATUS_CONNECTION_ERROR; }
		return 0;
	}
	int Find(int from) { for (int i = from; i + 1 < raw.Count; i++) if (raw[i] == 13 && raw[i + 1] == 10) return i; return -1; }
	void Read()
	{
		if (!head)
		{
			int end = -1;
			for (int i = 0; i + 3 < raw.Count; i++) if (raw[i] == 13 && raw[i + 1] == 10 && raw[i + 2] == 13 && raw[i + 3] == 10) { end = i; break; }
			if (end < 0) return;
			var lines = Encoding.ASCII.GetString(raw.GetRange(0, end).ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.None);
			raw.RemoveRange(0, end + 4);
			var f = lines[0].Split(' ');
			int.TryParse(f.Length > 1 ? f[1] : "0", out code);
			foreach (var l in lines)
			{
				int c = l.IndexOf(':');
				if (c < 0) continue;
				string k = l.Substring(0, c).Trim().ToLowerInvariant(), v = l.Substring(c + 1).Trim();
				if (k == "content-length") long.TryParse(v, out left);
				if (k == "transfer-encoding" && v.ToLowerInvariant().Contains("chunked")) { chunked = true; }
			}
			if (chunked) left = -1;
			head = true;
			status = STATUS_BODY;
		}
		while (chunked)
		{
			int e = Find(0);
			if (e < 0) return;
			var t = Encoding.ASCII.GetString(raw.GetRange(0, e).ToArray()).Split(';')[0].Trim();
			if (!int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int n)) { status = STATUS_CONNECTION_ERROR; return; }
			if (raw.Count < e + 2 + n + 2) return;
			if (n > 0) ready.Enqueue(raw.GetRange(e + 2, n).ToArray());
			raw.RemoveRange(0, e + 2 + n + 2);
			if (n == 0) { chunked = false; left = 0; }
		}
		if (left != 0 && raw.Count > 0)
		{
			int n = left < 0 ? raw.Count : (int)Math.Min(left, raw.Count);
			ready.Enqueue(raw.GetRange(0, n).ToArray());
			raw.RemoveRange(0, n);
			if (left > 0) left -= n;
		}
		if (left == 0 && ready.Count == 0) status = STATUS_CONNECTED;
	}
	public Var read_response_body_chunk()
	{
		if (ready.Count == 0) return new ListB();
		var b = ready.Dequeue();
		if (ready.Count == 0 && left == 0 && !chunked) status = STATUS_CONNECTED;
		return new ListB(b);
	}
}

/// <summary>Download in the background, also over TLS.</summary>
public class HTTPRequest : Node
{
	public const long RESULT_SUCCESS = 0, RESULT_CANT_CONNECT = 2, RESULT_CONNECTION_ERROR = 4, RESULT_BODY_SIZE_LIMIT_EXCEEDED = 7, RESULT_REQUEST_FAILED = 8, RESULT_DOWNLOAD_FILE_CANT_OPEN = 9, RESULT_TIMEOUT = 13;
	public Var use_threads = false, max_redirects = 8, accept_gzip = true, timeout = 0.0, body_size_limit = -1, download_file = "", request_completed = new Signal("request_completed");
	HttpWebRequest http;
	long done, total = -1;
	volatile bool stopped;
	readonly ConcurrentQueue<Action> news = new ConcurrentQueue<Action>();
	public HTTPRequest() { hooks |= Hook.process; }
	public Var get_downloaded_bytes() => System.Threading.Interlocked.Read(ref done);
	public Var get_body_size() => total;
	public Var cancel_request() { stopped = true; try { http?.Abort(); } catch (Exception) { } return default; }
	public override Var _process(Var dt) { while (news.TryDequeue(out var a)) a(); return default; }
	public Var request(Var url) => request(url, new ListS(), 0, "");
	public Var request(Var url, Var headers) => request(url, headers, 0, "");
	public Var request(Var url, Var headers, Var method, Var body)
	{
		try
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)12288;
			http = (HttpWebRequest)WebRequest.Create(url.Str);
			http.MaximumAutomaticRedirections = Math.Max(1, (int)max_redirects.I);
			http.AllowAutoRedirect = max_redirects.I > 0;
			int ms = timeout.R > 0 ? (int)(timeout.R * 1000) : 100000;
			http.Timeout = ms; http.ReadWriteTimeout = Math.Min(ms, 60000);
			foreach (var h in new Walk(headers))
			{
				var t = h.Str;
				int c = t.IndexOf(':');
				string k = t.Substring(0, c), v = t.Substring(c + 1).Trim();
				if (k.ToLowerInvariant() == "user-agent") http.UserAgent = v; else http.Headers[k] = v;
			}
		}
		catch (Exception) { return 1; }
		long limit = body_size_limit.I;
		string file = download_file.Str == "" ? "" : Files.Real(download_file.Str);
		stopped = false;
		var web = http;
		var clock = System.Diagnostics.Stopwatch.StartNew();
		double most = timeout.R;
		Task.Run(() =>
		{
			long result = RESULT_SUCCESS;
			int code = 0;
			var b = new byte[0];
			try
			{
				HttpWebResponse r;
				try { r = (HttpWebResponse)web.GetResponse(); }
				catch (WebException e) when (e.Response is HttpWebResponse bad) { r = bad; }
				using (r)
				using (var from = r.GetResponseStream())
				using (var to = file == "" ? (Stream)new MemoryStream() : new FileStream(file, FileMode.Create, System.IO.FileAccess.Write))
				{
					code = (int)r.StatusCode;
					total = r.ContentLength;
					var part = new byte[65536];
					int n;
					while ((n = from.Read(part, 0, part.Length)) > 0)
					{
						if (stopped) return;
						if (limit >= 0 && System.Threading.Interlocked.Add(ref done, n) > limit) { result = RESULT_BODY_SIZE_LIMIT_EXCEEDED; break; }
						if (limit < 0) System.Threading.Interlocked.Add(ref done, n);
						if (most > 0 && clock.Elapsed.TotalSeconds > most) { result = RESULT_TIMEOUT; break; }
						to.Write(part, 0, n);
					}
					if (to is MemoryStream m) b = m.ToArray();
				}
			}
			catch (WebException e) { result = e.Status == WebExceptionStatus.Timeout ? RESULT_TIMEOUT : RESULT_CANT_CONNECT; }
			catch (Exception) { result = RESULT_CONNECTION_ERROR; }
			if (!stopped) news.Enqueue(() => { if (!stopped) ((Signal)request_completed.O_).emit(result, code, new ListS(), new ListB(b)); });
		});
		return 0;
	}
	protected override void Left() { cancel_request(); base.Left(); }
}
}
