using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace TidesRuntime
{
public sealed class HashingContext : RefCounted
{
	public const long HASH_MD5 = 0, HASH_SHA1 = 1, HASH_SHA256 = 2;
	IncrementalHash h;
	public static byte[] Sha(byte[] b) { using (var s = SHA256.Create()) return s.ComputeHash(b); }
	public static string Hex(byte[] b) { var t = new StringBuilder(b.Length * 2); foreach (byte v in b) t.Append(v.ToString("x2")); return t.ToString(); }
	public Var start(Var kind) { h = IncrementalHash.CreateHash(kind.I == 0 ? HashAlgorithmName.MD5 : kind.I == 1 ? HashAlgorithmName.SHA1 : HashAlgorithmName.SHA256); return 0; }
	public Var update(Var b) { var l = (ListB)b.O_; h.AppendData(l.a, 0, l.Count); return 0; }
	public Var finish() { var r = h.GetHashAndReset(); h.Dispose(); h = null; return new ListB(r); }
}

public static class Marshalls
{
	public static Var raw_to_base64(Var b) => Convert.ToBase64String(((ListB)b.O_).Exact());
	public static Var base64_to_raw(Var s) { try { return new ListB(Convert.FromBase64String(s.Str)); } catch (FormatException) { return new ListB(); } }
	public static Var utf8_to_base64(Var s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s.Str));
	public static Var base64_to_utf8(Var s) { try { return Encoding.UTF8.GetString(Convert.FromBase64String(s.Str)); } catch (FormatException) { return ""; } }
}

/// <summary>RSA key in the usual PEM text form.</summary>
public sealed class CryptoKey : Resource
{
	public RSAParameters key;
	public bool ready, secret;

	static void Length(List<byte> o, int n)
	{
		if (n < 128) { o.Add((byte)n); return; }
		if (n < 256) { o.Add(0x81); o.Add((byte)n); return; }
		o.Add(0x82); o.Add((byte)(n >> 8)); o.Add((byte)n);
	}
	static byte[] Wrap(byte tag, params byte[][] parts)
	{
		int n = 0;
		foreach (var p in parts) n += p.Length;
		var o = new List<byte> { tag };
		Length(o, n);
		foreach (var p in parts) o.AddRange(p);
		return o.ToArray();
	}
	static byte[] Number(byte[] v)
	{
		int i = 0;
		while (i < v.Length - 1 && v[i] == 0) i++;
		var o = new List<byte>();
		if ((v[i] & 128) != 0) o.Add(0);
		for (; i < v.Length; i++) o.Add(v[i]);
		return Wrap(2, o.ToArray());
	}
	static readonly byte[] RSA_ID = { 0x30, 0x0D, 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 0x01, 0x01, 0x01, 0x05, 0x00 };
	static string Pem(string name, byte[] b)
	{
		var t = Convert.ToBase64String(b);
		var o = new StringBuilder("-----BEGIN " + name + "-----\n");
		for (int i = 0; i < t.Length; i += 64) o.Append(t, i, Math.Min(64, t.Length - i)).Append('\n');
		return o.Append("-----END " + name + "-----\n").ToString();
	}
	public Var save_to_string() => save_to_string(false);
	public Var save_to_string(Var open)
	{
		if (!ready) return "";
		if (open.Ok) return Pem("PUBLIC KEY", Wrap(0x30, RSA_ID, Wrap(3, new byte[1], Wrap(0x30, Number(key.Modulus), Number(key.Exponent)))));
		if (!secret) return "";
		return Pem("RSA PRIVATE KEY", Wrap(0x30, Number(new byte[1]), Number(key.Modulus), Number(key.Exponent), Number(key.D), Number(key.P), Number(key.Q), Number(key.DP), Number(key.DQ), Number(key.InverseQ)));
	}
	public Var save(Var path) => save(path, false);
	public Var save(Var path, Var open) { var t = save_to_string(open).Str; return t != "" && Files.Store(path.Str, Encoding.ASCII.GetBytes(t)) ? 0 : 1; }
	public Var load(Var path) => load(path, false);
	public Var load(Var path, Var open) { var b = Files.Bytes(path.Str); return b == null ? 7 : load_from_string(Encoding.ASCII.GetString(b), open); }
	public Var load_from_string(Var text) => load_from_string(text, false);

	struct Der
	{
		public byte[] b;
		public int i, end;
		public Der Open(byte tag)
		{
			if (i >= end || b[i++] != tag) throw new FormatException();
			int n = b[i++];
			if (n >= 128) { int k = n & 127; if (k > 3) throw new FormatException(); n = 0; while (k-- > 0) n = n << 8 | b[i++]; }
			if (n < 0 || i + n > end) throw new FormatException();
			var r = new Der { b = b, i = i, end = i + n };
			i += n;
			return r;
		}
		public byte[] Number(int size = 0)
		{
			var d = Open(2);
			while (d.i < d.end - 1 && d.b[d.i] == 0) d.i++;
			int n = d.end - d.i;
			var r = new byte[Math.Max(n, size)];
			Array.Copy(d.b, d.i, r, r.Length - n, n);
			return r;
		}
	}
	public Var load_from_string(Var text, Var open)
	{
		ready = secret = false;
		try
		{
			var t = text.Str;
			int a = t.IndexOf("-----BEGIN ", StringComparison.Ordinal), b = t.IndexOf("-----", a + 11, StringComparison.Ordinal), c = t.IndexOf("-----END", b + 5, StringComparison.Ordinal);
			if (a < 0 || b < 0 || c < 0) return 1;
			var name = t.Substring(a + 11, b - a - 11);
			var raw = Convert.FromBase64String(t.Substring(b + 5, c - b - 5).Trim('\0', '\n', '\r', ' '));
			var d = new Der { b = raw, end = raw.Length }.Open(0x30);
			if (name == "PUBLIC KEY")
			{
				if (!open.Ok) return 1;
				d.Open(0x30);
				var bits = d.Open(3);
				bits.i++;
				var k = bits.Open(0x30);
				key = new RSAParameters { Modulus = k.Number(), Exponent = k.Number() };
				ready = true;
				return 0;
			}
			if (open.Ok) return 1;
			if (name == "PRIVATE KEY") { d.Number(); d.Open(0x30); d = d.Open(4).Open(0x30); }
			else if (name != "RSA PRIVATE KEY") return 1;
			d.Number();
			var n = d.Number();
			int h = n.Length / 2;
			key = new RSAParameters { Modulus = n, Exponent = d.Number(), D = d.Number(n.Length), P = d.Number(h), Q = d.Number(h), DP = d.Number(h), DQ = d.Number(h), InverseQ = d.Number(h) };
			ready = secret = true;
			return 0;
		}
		catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is ArgumentException) { return 1; }
	}
	public Var is_public_only() => !secret;
}

public sealed class Crypto : RefCounted
{
	public Var generate_random_bytes(Var n) { var b = new byte[n.I]; using (var r = RandomNumberGenerator2()) r.GetBytes(b); return new ListB(b); }
	static System.Security.Cryptography.RandomNumberGenerator RandomNumberGenerator2() => System.Security.Cryptography.RandomNumberGenerator.Create();
	public Var generate_rsa(Var size)
	{
		using (var r = RSA.Create())
		{
			r.KeySize = (int)size.I;
			return new CryptoKey { key = r.ExportParameters(true), ready = true, secret = true };
		}
	}
	public Var sign(Var kind, Var digest, Var key)
	{
		var k = key.O_ as CryptoKey;
		if (k == null || !k.secret) return new ListB();
		using (var r = RSA.Create()) { r.ImportParameters(k.key); return new ListB(r.SignHash(((ListB)digest.O_).Exact(), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)); }
	}
	public Var verify(Var kind, Var digest, Var signature, Var key)
	{
		var k = key.O_ as CryptoKey;
		if (k == null || !k.ready) return false;
		try
		{
			using (var r = RSA.Create())
			{
				r.ImportParameters(new RSAParameters { Modulus = k.key.Modulus, Exponent = k.key.Exponent });
				return r.VerifyHash(((ListB)digest.O_).Exact(), ((ListB)signature.O_).Exact(), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
			}
		}
		catch (CryptographicException) { return false; }
	}
	public Var hmac_digest(Var kind, Var key, Var message) { using (var h = new HMACSHA256(((ListB)key.O_).Exact())) return new ListB(h.ComputeHash(((ListB)message.O_).Exact())); }
	public Var constant_time_compare(Var a, Var b)
	{
		ListB x = (ListB)a.O_, y = (ListB)b.O_;
		if (x.Count != y.Count) return false;
		int d = 0;
		for (int i = 0; i < x.Count; i++) d |= x.a[i] ^ y.a[i];
		return d == 0;
	}
}

public sealed class RegEx : RefCounted
{
	System.Text.RegularExpressions.Regex r;
	public static Var create_from_string(Var p) => create_from_string(p, true);
	public static Var create_from_string(Var p, Var loud) { var x = new RegEx(); return x.compile(p).I == 0 ? (Var)x : default; }
	public Var compile(Var p)
	{
		try { r = new System.Text.RegularExpressions.Regex(p.Str, System.Text.RegularExpressions.RegexOptions.CultureInvariant); return 0; }
		catch (ArgumentException e) { G.Fault("Pattern: " + e.Message); return 1; }
	}
	public Var is_valid() => r != null;
	public Var search(Var s) { var m = r.Match(s.Str); return m.Success ? (Var)new RegExMatch(m) : default; }
	public Var search_all(Var s) { var a = new Arr(); foreach (System.Text.RegularExpressions.Match m in r.Matches(s.Str)) a.Add(new RegExMatch(m)); return a; }
	public Var sub(Var s, Var by) => sub(s, by, false);
	public Var sub(Var s, Var by, Var all) => r.Replace(s.Str, by.Str, all.Ok ? -1 : 1);
}
public sealed class RegExMatch : RefCounted
{
	readonly System.Text.RegularExpressions.Match m;
	public RegExMatch(System.Text.RegularExpressions.Match v) { m = v; }
	public Var get_string() => m.Value;
	public Var get_string(Var i) => i.K_ == Var.STRING ? m.Groups[i.Str].Value : m.Groups[(int)i.I].Value;
	public Var get_start() => m.Index;
	public Var get_end() => m.Index + m.Length;
}
}
