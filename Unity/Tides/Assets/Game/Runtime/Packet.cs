using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TidesRuntime
{
/// <summary>Binary form of values for saves and network packets, identical to the format of the original game.</summary>
public static class Packet
{
	const int BIG = 1 << 16;

	public static byte[] Write(in Var v)
	{
		var m = new MemoryStream();
		var w = new BinaryWriter(m);
		Put(w, v, 0);
		w.Flush();
		return m.ToArray();
	}
	static void Pad(BinaryWriter w, int n) { while ((n++ & 3) != 0) w.Write((byte)0); }
	static void Text(BinaryWriter w, string s) { var b = Encoding.UTF8.GetBytes(s); w.Write(b.Length); w.Write(b); Pad(w, b.Length); }
	static void Put(BinaryWriter w, in Var v, int depth)
	{
		if (depth > 100) { G.Fault("Value nested too deeply"); w.Write(0); return; }
		switch (v.K_)
		{
			case Var.BOOL: w.Write(v.K_); w.Write(v.N_ != 0 ? 1 : 0); return;
			case Var.INT:
				if (v.N_ == (int)v.N_) { w.Write(v.K_); w.Write((int)v.N_); }
				else { w.Write(v.K_ | BIG); w.Write(v.N_); }
				return;
			case Var.FLOAT:
				if ((float)v.D_ == v.D_) { w.Write(v.K_); w.Write((float)v.D_); }
				else { w.Write(v.K_ | BIG); w.Write(v.D_); }
				return;
			case Var.STRING: w.Write(v.K_); Text(w, (string)v.O_); return;
			case Var.VEC2: w.Write(v.K_); w.Write(v.X_); w.Write(v.Y_); return;
			case Var.VEC2I: w.Write(v.K_); w.Write((int)v.X_); w.Write((int)v.Y_); return;
			case Var.VEC3: w.Write(v.K_); w.Write(v.X_); w.Write(v.Y_); w.Write(v.Z_); return;
			case Var.VEC3I: w.Write(v.K_); w.Write((int)v.X_); w.Write((int)v.Y_); w.Write((int)v.Z_); return;
			case Var.RECT2: case Var.VEC4: case Var.QUAT: case Var.COLOR: w.Write(v.K_); w.Write(v.X_); w.Write(v.Y_); w.Write(v.Z_); w.Write(v.W_); return;
			case Var.BASIS: case Var.XFORM: w.Write(v.K_); foreach (float f in v.M) w.Write(f); return;
			case Var.DICT:
			{
				var d = v.Map;
				w.Write(v.K_);
				w.Write(d.Count);
				for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) { Put(w, d.KeyAt(i), depth + 1); Put(w, d.ValueAt(i), depth + 1); }
				return;
			}
			case Var.ARRAY:
			{
				w.Write(v.K_);
				var s = v.List;
				w.Write(s.Count);
				for (int i = 0; i < s.Count; i++) Put(w, s.At(i), depth + 1);
				return;
			}
			case Var.PBYTE: { var l = (ListB)v.O_; w.Write(v.K_); w.Write(l.Count); w.Write(l.a, 0, l.Count); Pad(w, l.Count); return; }
			case Var.PINT: { var l = (ListI)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) w.Write(l.a[i]); return; }
			case Var.PFLOAT: { var l = (ListF)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) w.Write(l.a[i]); return; }
			case Var.PSTRING: { var l = (ListS)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) { var b = Encoding.UTF8.GetBytes(l.a[i]); w.Write(b.Length + 1); w.Write(b); w.Write((byte)0); Pad(w, b.Length + 1); } return; }
			case Var.PVEC2: { var l = (List2)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) { w.Write(l.a[i].x); w.Write(l.a[i].y); } return; }
			case Var.PVEC3: { var l = (List3)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) { w.Write(l.a[i].x); w.Write(l.a[i].y); w.Write(l.a[i].z); } return; }
			case Var.PCOLOR: { var l = (ListC)v.O_; w.Write(v.K_); w.Write(l.Count); for (int i = 0; i < l.Count; i++) { w.Write(l.a[i].x); w.Write(l.a[i].y); w.Write(l.a[i].z); w.Write(l.a[i].w); } return; }
			case Var.NIL: w.Write(0); return;
		}
		G.Fault("Cannot store " + G.TypeName(v.K_));
		w.Write(0);
	}

	sealed class Bad : Exception { }
	sealed class Reader
	{
		public byte[] b;
		public int i, n;
		public int budget = 4000000;
		public void Need(long k) { if (k < 0 || k > n - i) throw new Bad(); }
		public int Int() { Need(4); int v = b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24; i += 4; return v; }
		public float Float() { Need(4); float v = BitConverter.ToSingle(b, i); i += 4; return v; }
		public int Count(int size) { int c = Int() & 0x7fffffff; if ((long)c * size > n - i) throw new Bad(); return c; }
		public void Pad(int k) { while ((k++ & 3) != 0) { Need(1); i++; } }
		public string Text() { int c = Count(1); var s = Encoding.UTF8.GetString(b, i, c); i += c; Pad(c); return s; }
	}
	/// <summary>Null when the bytes are damaged.</summary>
	public static Var Read(byte[] b, int n)
	{
		try { return Take(new Reader { b = b, n = n }, 0); }
		catch (Bad) { return default; }
	}
	static Var Take(Reader r, int depth)
	{
		if (depth > 100 || --r.budget < 0) throw new Bad();
		int head = r.Int(), k = head & 0xff;
		switch (k)
		{
			case Var.NIL: return default;
			case Var.BOOL: return r.Int() != 0;
			case Var.INT: if ((head & BIG) != 0) { r.Need(8); long v = BitConverter.ToInt64(r.b, r.i); r.i += 8; return v; } return r.Int();
			case Var.FLOAT: if ((head & BIG) != 0) { r.Need(8); double v = BitConverter.ToDouble(r.b, r.i); r.i += 8; return v; } return r.Float();
			case Var.STRING: case 21: return r.Text();
			case Var.VEC2: { float x = r.Float(); return Var.V2(x, r.Float()); }
			case Var.VEC2I: { int x = r.Int(); return Var.V2i(x, r.Int()); }
			case Var.VEC3: { float x = r.Float(), y = r.Float(); return Var.V3(x, y, r.Float()); }
			case Var.VEC3I: { int x = r.Int(), y = r.Int(); return Var.F(k, x, y, r.Int()); }
			case Var.RECT2: case Var.VEC4: case Var.QUAT: case Var.COLOR: { float x = r.Float(), y = r.Float(), z = r.Float(); return Var.F(k, x, y, z, r.Float()); }
			case Var.BASIS: case Var.XFORM: { var m = new float[k == Var.BASIS ? 9 : 12]; for (int i = 0; i < m.Length; i++) m[i] = r.Float(); return Var.Box(k, m); }
			case Var.DICT:
			{
				int c = r.Count(8);
				var d = new Dict();
				for (int i = 0; i < c; i++) { Var key = Take(r, depth + 1); d.Set(key, Take(r, depth + 1)); }
				return d;
			}
			case Var.ARRAY:
			{
				int c = r.Count(4);
				var a = new Var[c];
				for (int i = 0; i < c; i++) a[i] = Take(r, depth + 1);
				return new Arr(a);
			}
			case Var.PBYTE: { int c = r.Count(1); var a = new byte[c]; Array.Copy(r.b, r.i, a, 0, c); r.i += c; r.Pad(c); return new ListB(a); }
			case Var.PINT: { int c = r.Count(4); var l = new ListI(); l.Resize(c); for (int i = 0; i < c; i++) l.a[i] = r.Int(); return l; }
			case Var.PFLOAT: { int c = r.Count(4); var l = new ListF(); l.Resize(c); for (int i = 0; i < c; i++) l.a[i] = r.Float(); return l; }
			case Var.PSTRING: { int c = r.Count(4); var l = new ListS(); l.Resize(c); for (int i = 0; i < c; i++) l.a[i] = r.Text().TrimEnd('\0'); return l; }
			case Var.PVEC2: { int c = r.Count(8); var l = new List2(); l.Resize(c); for (int i = 0; i < c; i++) { l.a[i].x = r.Float(); l.a[i].y = r.Float(); } return l; }
			case Var.PVEC3: { int c = r.Count(12); var l = new List3(); l.Resize(c); for (int i = 0; i < c; i++) { l.a[i].x = r.Float(); l.a[i].y = r.Float(); l.a[i].z = r.Float(); } return l; }
			case Var.PCOLOR: { int c = r.Count(16); var l = new ListC(); l.Resize(c); for (int i = 0; i < c; i++) { l.a[i].x = r.Float(); l.a[i].y = r.Float(); l.a[i].z = r.Float(); l.a[i].w = r.Float(); } return l; }
		}
		throw new Bad();
	}
}

/// <summary>JSON text.</summary>
public sealed class JSON : RefCounted
{
	public Var data;
	int line;
	string error = "";
	public Var parse(Var text)
	{
		var p = new Parser { s = text.Str };
		try { data = p.All(); error = ""; return 0; }
		catch (FormatException e) { data = default; error = e.Message; line = p.Line(); return 43; }
	}
	public Var get_error_message() => error;
	public Var get_error_line() => line;
	public static Var parse_string(Var text)
	{
		try { return new Parser { s = text.Str }.All(); }
		catch (FormatException) { return default; }
	}
	public static Var stringify(Var v) => stringify(v, "", true);
	public static Var stringify(Var v, Var indent) => stringify(v, indent, true);
	public static Var stringify(Var v, Var indent, Var sort)
	{
		var b = new StringBuilder();
		Put(b, v, indent.Str, 0, sort.Ok);
		return b.ToString();
	}
	static void Quote(StringBuilder b, string s)
	{
		b.Append('"');
		foreach (char c in s)
			switch (c)
			{
				case '"': b.Append("\\\""); break;
				case '\\': b.Append("\\\\"); break;
				case '\n': b.Append("\\n"); break;
				case '\r': b.Append("\\r"); break;
				case '\t': b.Append("\\t"); break;
				case '\b': b.Append("\\b"); break;
				case '\f': b.Append("\\f"); break;
				default: if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); break;
			}
		b.Append('"');
	}
	static void Row(StringBuilder b, string indent, int depth) { if (indent == "") return; b.Append('\n'); for (int i = 0; i < depth; i++) b.Append(indent); }
	static void Put(StringBuilder b, in Var v, string indent, int depth, bool sort)
	{
		if (depth > 64) { b.Append("null"); return; }
		switch (v.K_)
		{
			case Var.NIL: b.Append("null"); return;
			case Var.BOOL: b.Append(v.N_ != 0 ? "true" : "false"); return;
			case Var.INT: b.Append(v.N_.ToString(CultureInfo.InvariantCulture)); return;
			case Var.FLOAT: b.Append(double.IsInfinity(v.D_) || double.IsNaN(v.D_) ? "null" : Number(v.D_)); return;
			case Var.DICT:
			{
				var d = v.Map;
				if (d.Count == 0) { b.Append("{}"); return; }
				var keys = Bi.keys(v);
				if (sort) Bi.sort(keys);
				b.Append('{');
				for (int i = 0; i < d.Count; i++)
				{
					if (i > 0) b.Append(',');
					Row(b, indent, depth + 1);
					Var k = keys.List.At(i);
					Quote(b, k.Str);
					b.Append(indent == "" ? ":" : ": ");
					Put(b, d.Get(k), indent, depth + 1, sort);
				}
				Row(b, indent, depth);
				b.Append('}');
				return;
			}
		}
		if (v.O_ is Seq s)
		{
			if (s.Count == 0) { b.Append("[]"); return; }
			b.Append('[');
			for (int i = 0; i < s.Count; i++) { if (i > 0) b.Append(','); Row(b, indent, depth + 1); Put(b, s.At(i), indent, depth + 1, sort); }
			Row(b, indent, depth);
			b.Append(']');
			return;
		}
		Quote(b, G.Repr(v));
	}
	static string Number(double v)
	{
		if (Math.Abs(v) < 1e18 && v == (long)v) return ((long)v).ToString(CultureInfo.InvariantCulture) + ".0";
		return v.ToString("G15", CultureInfo.InvariantCulture).ToLowerInvariant();
	}

	/// <summary>Also reads the value notation of settings files: Vector2(1, 2), Color(…).</summary>
	public sealed class Parser
	{
		public string s;
		public int i;
		public bool free;
		FormatException Bad(string t) => new FormatException(t + " at " + i);
		public int Line() { int n = 1; for (int k = 0; k < i && k < s.Length; k++) if (s[k] == '\n') n++; return n; }
		public void Space() { while (i < s.Length && s[i] <= 32) i++; }
		public Var All() { Var v = Value(0); Space(); if (i < s.Length && !free) throw Bad("Unexpected text"); return v; }
		public Var Value(int depth)
		{
			if (depth > 200) throw Bad("Too deep");
			Space();
			if (i >= s.Length) throw Bad("Unexpected end");
			char c = s[i];
			if (c == '{')
			{
				i++;
				var d = new Dict();
				Space();
				if (i < s.Length && s[i] == '}') { i++; return d; }
				for (; ; )
				{
					Space();
					if (!free && (i >= s.Length || s[i] != '"')) throw Bad("Key expected");
					Var k = Value(depth + 1);
					Space();
					if (i >= s.Length || s[i++] != ':') throw Bad("':' expected");
					d.Set(k, Value(depth + 1));
					Space();
					if (i >= s.Length) throw Bad("'}' expected");
					if (s[i] == ',') { i++; Space(); if (i < s.Length && s[i] == '}') { i++; return d; } continue; }
					if (s[i++] == '}') return d;
					throw Bad("',' expected");
				}
			}
			if (c == '[') { i++; return List(']', depth); }
			if (c == '"') return Quoted();
			if (free && c == '&') { i++; return Quoted(); }
			if (c == '-' || c == '+' || c >= '0' && c <= '9' || c == '.')
			{
				int a = i++;
				bool whole = true;
				while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || (s[i] == '-' || s[i] == '+') && (s[i - 1] == 'e' || s[i - 1] == 'E'))) { if (!char.IsDigit(s[i])) whole = false; i++; }
				var t = s.Substring(a, i - a);
				if (free && whole && long.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long n)) return n;
				if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) throw Bad("Bad number");
				return v;
			}
			int w = i;
			while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
			var word = s.Substring(w, i - w);
			if (word == "true") return true;
			if (word == "false") return false;
			if (word == "null") return default;
			if (free)
			{
				if (word == "inf") return double.PositiveInfinity;
				if (word == "nan") return double.NaN;
				Space();
				if (i < s.Length && s[i] == '(')
				{
					i++;
					var a = List(')', depth).List;
					float F(int k) => k < a.Count ? (float)a.At(k).R : 0;
					switch (word)
					{
						case "Vector2": return Var.V2(F(0), F(1));
						case "Vector2i": return Var.V2i((long)F(0), (long)F(1));
						case "Vector3": return Var.V3(F(0), F(1), F(2));
						case "Color": return Var.Col(F(0), F(1), F(2), a.Count > 3 ? F(3) : 1);
						case "Rect2": return Var.F(Var.RECT2, F(0), F(1), F(2), F(3));
						case "PackedStringArray": { var r = new ListS(); r.Extend(a); return r; }
						case "PackedByteArray": { var r = new ListB(); r.Extend(a); return r; }
						case "PackedInt32Array": { var r = new ListI(); r.Extend(a); return r; }
						case "PackedFloat32Array": { var r = new ListF(); r.Extend(a); return r; }
					}
				}
			}
			throw Bad("Unexpected '" + word + "'");
		}
		Var List(char end, int depth)
		{
			var a = new Arr();
			Space();
			if (i < s.Length && s[i] == end) { i++; return a; }
			for (; ; )
			{
				a.Add(Value(depth + 1));
				Space();
				if (i >= s.Length) throw Bad("List not closed");
				if (s[i] == ',') { i++; Space(); if (i < s.Length && s[i] == end) { i++; return a; } continue; }
				if (s[i++] == end) return a;
				throw Bad("',' expected");
			}
		}
		Var Quoted()
		{
			i++;
			var b = new StringBuilder();
			for (; ; )
			{
				if (i >= s.Length) throw Bad("Text not closed");
				char c = s[i++];
				if (c == '"') return b.ToString();
				if (c != '\\') { b.Append(c); continue; }
				if (i >= s.Length) throw Bad("Text not closed");
				c = s[i++];
				switch (c)
				{
					case 'n': b.Append('\n'); break;
					case 't': b.Append('\t'); break;
					case 'r': b.Append('\r'); break;
					case 'b': b.Append('\b'); break;
					case 'f': b.Append('\f'); break;
					case 'u':
						if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int u)) throw Bad("Bad character code");
						b.Append((char)u);
						i += 4;
						break;
					default: b.Append(c); break;
				}
			}
		}
	}
}

/// <summary>Settings file with sections.</summary>
public sealed class ConfigFile : RefCounted
{
	readonly Dict all = new Dict();
	public Var load(Var path) { var b = Files.Bytes(path.Str); return b == null ? 7 : parse(Encoding.UTF8.GetString(b)); }
	public Var parse(Var text)
	{
		var p = new JSON.Parser { s = text.Str, free = true };
		var section = "";
		try
		{
			for (; ; )
			{
				p.Space();
				if (p.i >= p.s.Length) return 0;
				if (p.s[p.i] == ';' || p.s[p.i] == '#') { while (p.i < p.s.Length && p.s[p.i] != '\n') p.i++; continue; }
				if (p.s[p.i] == '[') { int e = p.s.IndexOf(']', p.i); if (e < 0) return 43; section = p.s.Substring(p.i + 1, e - p.i - 1).Trim(); p.i = e + 1; continue; }
				int q = p.s.IndexOf('=', p.i);
				if (q < 0) return 43;
				var key = p.s.Substring(p.i, q - p.i).Trim().Trim('"');
				p.i = q + 1;
				set_value(section, key, p.Value(0));
			}
		}
		catch (FormatException) { return 43; }
	}
	public static string Literal(in Var v)
	{
		string N(float f) => Text.Real(f, true).Replace(".0", "");
		switch (v.K_)
		{
			case Var.NIL: return "null";
			case Var.STRING: return "\"" + v.Str.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
			case Var.VEC2: return "Vector2(" + N(v.X_) + ", " + N(v.Y_) + ")";
			case Var.VEC2I: return "Vector2i(" + (long)v.X_ + ", " + (long)v.Y_ + ")";
			case Var.VEC3: return "Vector3(" + N(v.X_) + ", " + N(v.Y_) + ", " + N(v.Z_) + ")";
			case Var.COLOR: return "Color(" + N(v.X_) + ", " + N(v.Y_) + ", " + N(v.Z_) + ", " + N(v.W_) + ")";
			case Var.DICT: { var b = new StringBuilder("{"); var d = v.Map; for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) b.Append(b.Length > 1 ? ",\n" : "\n").Append(Literal(d.KeyAt(i))).Append(": ").Append(Literal(d.ValueAt(i))); return b.Append(d.Count > 0 ? "\n}" : "}").ToString(); }
		}
		if (v.O_ is Seq s) { var b = new StringBuilder(v.K_ == Var.ARRAY ? "[" : G.TypeName(v.K_) + "("); for (int i = 0; i < s.Count; i++) b.Append(i > 0 ? ", " : "").Append(Literal(s.At(i))); return b.Append(v.K_ == Var.ARRAY ? "]" : ")").ToString(); }
		return G.Repr(v);
	}
	public Var encode_to_text()
	{
		var b = new StringBuilder();
		for (int i = all.Next(0); i >= 0; i = all.Next(i + 1))
		{
			if (all.KeyAt(i).Str != "") b.Append(b.Length > 0 ? "\n[" : "[").Append(all.KeyAt(i).Str).Append("]\n\n");
			var d = all.ValueAt(i).Map;
			for (int k = d.Next(0); k >= 0; k = d.Next(k + 1)) b.Append(d.KeyAt(k).Str).Append('=').Append(Literal(d.ValueAt(k))).Append('\n');
		}
		return b.ToString();
	}
	public Var save(Var path) => Files.Store(path.Str, Encoding.UTF8.GetBytes(encode_to_text().Str)) ? 0 : 1;
	public Var set_value(Var section, Var key, Var v) { if (!all.Has(section)) all.Set(section, new Dict()); all.Get(section).Map.Set(key, v); return default; }
	public Var get_value(Var section, Var key) => get_value(section, key, default);
	public Var get_value(Var section, Var key, Var other) => all.Has(section) ? all.Get(section).Map.Get(key, other) : other;
	public Var has_section(Var section) => all.Has(section);
	public Var has_section_key(Var section, Var key) => all.Has(section) && all.Get(section).Map.Has(key);
	public Var get_sections() { var r = new ListS(); r.Extend(Bi.keys(all).List); return r; }
	public Var get_section_keys(Var section) { var r = new ListS(); if (all.Has(section)) r.Extend(Bi.keys(all.Get(section)).List); return r; }
	public Var erase_section_key(Var section, Var key) { if (all.Has(section)) all.Get(section).Map.Remove(key); return default; }
	public Var clear() { all.Clear(); return default; }
}
}
