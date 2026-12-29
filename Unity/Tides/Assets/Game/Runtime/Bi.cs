using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TidesRuntime
{
/// <summary>Methods of the plain values: text, vectors, colours, rectangles, lists, dictionaries, transforms and functions.</summary>
public static class Bi
{
	static Var No(in Var v, string name) { G.Fault("No '" + name + "()' on " + G.TypeName(v.K_)); return default; }
	static float F(in Var v) => (float)v.R;
	static Var V(F3 v) => Var.V3(v.x, v.y, v.z);
	static bool Flat(in Var v) => v.K_ == Var.VEC2 || v.K_ == Var.VEC2I;

	// ------------------------------------------------ lists and dictionaries
	public static Var size(Var v) => v.O_ is Seq s ? s.Count : v.O_ is Dict d ? d.Count : No(v, "size");
	public static Var is_empty(Var v) => v.O_ is Seq s ? s.Count == 0 : v.O_ is Dict d ? d.Count == 0 : v.O_ is string t ? t.Length == 0 : No(v, "is_empty");
	public static Var append(Var v, Var x) { if (v.O_ is Seq s) s.Add(x); else No(v, "append"); return default; }
	public static Var push_back(Var v, Var x) => append(v, x);
	public static Var append_array(Var v, Var x) { if (v.O_ is Seq s && x.O_ is Seq q) s.Extend(ReferenceEquals(s, q) ? q.Copy() : q); else No(v, "append_array"); return default; }
	public static Var push_front(Var v, Var x) { v.List.Insert(0, x); return default; }
	public static Var insert(Var v, Var i, Var x)
	{
		if (v.O_ is string t) return t.Insert((int)i.I, x.Str);
		int k = (int)i.I;
		var s = v.List;
		if (k < 0) k += s.Count;
		if (k < 0 || k > s.Count) { G.Fault("insert out of range"); return 1; }
		s.Insert(k, x);
		return 0;
	}
	public static Var resize(Var v, Var n) { var s = v.List; int c = (int)n.I, was = s.Count; s.Resize(c); if (s is ListS t) for (int i = was; i < c; i++) t.a[i] = ""; return 0; }
	public static Var fill(Var v, Var x) { var s = v.List; for (int i = 0; i < s.Count; i++) s.Put(i, x); return default; }
	public static Var clear(Var v) { if (v.O_ is Dict d) d.Clear(); else if (v.O_ is Seq s) s.Resize(0); else No(v, "clear"); return default; }
	public static Var remove_at(Var v, Var i) { v.List.RemoveAt((int)i.I); return default; }
	public static Var erase(Var v, Var x)
	{
		if (v.O_ is Dict d) return d.Remove(x);
		if (v.O_ is Seq s) { int i = s.Find(x); if (i >= 0) s.RemoveAt(i); return i >= 0; }
		return No(v, "erase");
	}
	public static Var has(Var v, Var x) => v.O_ is Dict d ? d.Has(x) : v.O_ is Seq s ? s.Find(x) >= 0 : No(v, "has");
	public static Var has_all(Var v, Var x) { foreach (var k in new Walk(x)) if (!has(v, k).Ok) return false; return true; }
	public static Var get(Var v, Var k) => v.O_ is Dict d ? d.Get(k, default) : v.O_ is Seq s ? s.Read(k) : No(v, "get");
	public static Var get(Var v, Var k, Var other) => v.O_ is Dict d ? d.Get(k, other) : No(v, "get");
	public static Var set(Var v, Var k, Var x) { v[k] = x; return true; }
	public static Var get_or_add(Var v, Var k, Var other) { var d = v.Map; if (!d.Has(k)) d.Set(k, other); return d.Get(k); }
	public static Var keys(Var v) { var d = v.Map; if (d == null) return No(v, "keys"); var a = new Var[d.Count]; int n = 0; for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) a[n++] = d.KeyAt(i); return new Arr(a); }
	public static Var values(Var v) { var d = v.Map; if (d == null) return No(v, "values"); var a = new Var[d.Count]; int n = 0; for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) a[n++] = d.ValueAt(i); return new Arr(a); }
	public static Var find_key(Var v, Var x) { var d = v.Map; for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) if (Var.Eq(d.ValueAt(i), x)) return d.KeyAt(i); return default; }
	public static Var merge(Var v, Var x, Var over = default)
	{
		Dict d = v.Map, q = x.Map;
		for (int i = q.Next(0); i >= 0; i = q.Next(i + 1)) if (over.Ok || !d.Has(q.KeyAt(i))) d.Set(q.KeyAt(i), q.ValueAt(i));
		return default;
	}
	static Var Deep(in Var v)
	{
		if (v.O_ is Dict d) { var r = d.Copy(); for (int i = r.Next(0); i >= 0; i = r.Next(i + 1)) r.SetAt(i, Deep(r.ValueAt(i))); return r; }
		if (v.O_ is Arr a) { var r = (Arr)a.Copy(); for (int i = 0; i < r.Count; i++) r.a[i] = Deep(r.a[i]); return r; }
		return v.O_ is Seq s ? s.Copy() : v;
	}
	public static Var duplicate(Var v, Var deep = default) => deep.Ok ? Deep(v) : v.O_ is Dict d ? d.Copy() : v.O_ is Seq s ? s.Copy() : No(v, "duplicate");
	public static Var hash(Var v) => (long)Hash.Of(v, 0);
	public static Var front(Var v) => v.List.Read(0);
	public static Var back(Var v) => v.List.Read(-1);
	public static Var pop_back(Var v) { var s = v.List; if (s.Count == 0) return default; Var r = s.At(s.Count - 1); s.Resize(s.Count - 1); return r; }
	public static Var pop_front(Var v) { var s = v.List; if (s.Count == 0) return default; Var r = s.At(0); s.RemoveAt(0); return r; }
	public static Var pop_at(Var v, Var i) { var s = v.List; Var r = s.Read(i); s.RemoveAt((int)i.I); return r; }
	public static Var count(Var v, Var x)
	{
		if (v.O_ is string t) { int c = 0, at = 0; var w = x.Str; while (w != "" && (at = t.IndexOf(w, at, StringComparison.Ordinal)) >= 0) { c++; at += w.Length; } return c; }
		int n = 0;
		for (int i = 0; i < v.List.Count; i++) if (Var.Eq(v.List.At(i), x)) n++;
		return n;
	}
	public static Var reverse(Var v) { if (v.O_ is string t) { var c = t.ToCharArray(); Array.Reverse(c); return new string(c); } v.List.Reverse(); return default; }
	public static Var slice(Var v, Var a) => slice(v, a, int.MaxValue);
	public static Var slice(Var v, Var a, Var b)
	{
		var s = v.List;
		long i = a.I, j = b.I;
		if (i < 0) i += s.Count;
		if (j < 0) j += s.Count;
		i = Math.Max(0, Math.Min(i, s.Count));
		j = Math.Max(0, Math.Min(j, s.Count));
		return s.Slice((int)i, (int)j);
	}
	public static Var filter(Var v, Var f) { var r = new Arr(); var s = v.List; var fn = (Fn)f.O_; for (int i = 0; i < s.Count; i++) { Var x = s.At(i); if (fn.Call(x).Ok) r.Add(x); } return r; }
	public static Var map(Var v, Var f) { var r = new Arr(); var s = v.List; var fn = (Fn)f.O_; for (int i = 0; i < s.Count; i++) r.Add(fn.Call(s.At(i))); return r; }
	public static Var any(Var v, Var f) { var s = v.List; var fn = (Fn)f.O_; for (int i = 0; i < s.Count; i++) if (fn.Call(s.At(i)).Ok) return true; return false; }
	public static Var all(Var v, Var f) { var s = v.List; var fn = (Fn)f.O_; for (int i = 0; i < s.Count; i++) if (!fn.Call(s.At(i)).Ok) return false; return true; }
	public static Var reduce(Var v, Var f, Var start = default) { var s = v.List; var fn = (Fn)f.O_; int i = 0; if (start.K_ == Var.NIL && s.Count > 0) { start = s.At(0); i = 1; } for (; i < s.Count; i++) start = fn.Call(start, s.At(i)); return start; }
	public static Var pick_random(Var v) => v.List.Count == 0 ? default : v.List.At((int)(G.randi().I % v.List.Count));
	public static Var shuffle(Var v) { var s = v.List; for (int i = s.Count - 1; i > 0; i--) { int j = (int)(G.randi().I % (i + 1)); Var t = s.At(i); s.Put(i, s.At(j)); s.Put(j, t); } return default; }
	public static Var sort(Var v) { Sort(v.List, Var.Lt); return default; }
	public static Var sort_custom(Var v, Var f) { var fn = (Fn)f.O_; Sort(v.List, (in Var a, in Var b) => fn.Call(a, b).Ok); return default; }
	public static Var max(Var v) { var s = v.List; if (s.Count == 0) return default; Var r = s.At(0); for (int i = 1; i < s.Count; i++) { Var x = s.At(i); if (Var.Lt(r, x)) r = x; } return r; }
	public static Var min(Var v) { var s = v.List; if (s.Count == 0) return default; Var r = s.At(0); for (int i = 1; i < s.Count; i++) { Var x = s.At(i); if (Var.Lt(x, r)) r = x; } return r; }

	delegate bool Less(in Var a, in Var b);
	/// <summary>Same sorting steps as the original engine, so equal elements end up in the same order.</summary>
	static void Sort(Seq s, Less less)
	{
		int n = s.Count;
		if (n < 2) return;
		var a = new Var[n];
		for (int i = 0; i < n; i++) a[i] = s.At(i);
		int depth = 0;
		for (int k = n; k != 1; k >>= 1) depth++;
		Intro(a, 0, n, less, depth * 2);
		int head = Math.Min(n, 16);
		for (int i = 1; i < head; i++)
		{
			Var v = a[i];
			if (less(v, a[0])) { for (int j = i; j > 0; j--) a[j] = a[j - 1]; a[0] = v; }
			else Sink(a, i, v, less);
		}
		for (int i = head; i < n; i++) Sink(a, i, a[i], less);
		for (int i = 0; i < n; i++) s.Put(i, a[i]);
	}
	static void Sink(Var[] a, int at, Var v, Less less)
	{
		int next = at - 1;
		while (next >= 0 && less(v, a[next])) { a[at] = a[next]; at = next; next--; }
		a[at] = v;
	}
	static Var Middle(in Var a, in Var b, in Var c, Less less)
	{
		if (less(a, b)) return less(b, c) ? b : less(a, c) ? c : a;
		return less(a, c) ? a : less(b, c) ? c : b;
	}
	static void Intro(Var[] a, int first, int last, Less less, int depth)
	{
		while (last - first > 16)
		{
			if (depth == 0) { Heap(a, first, last, less); return; }
			depth--;
			Var pivot = Middle(a[first], a[first + (last - first) / 2], a[last - 1], less);
			int i = first, j = last;
			for (; ; )
			{
				while (i < last && less(a[i], pivot)) i++;
				j--;
				while (j > first && less(pivot, a[j])) j--;
				if (i >= j) break;
				Var t = a[i]; a[i] = a[j]; a[j] = t;
				i++;
			}
			Intro(a, i, last, less, depth);
			last = i;
		}
	}
	static void Adjust(Var[] a, int first, int hole, int len, Var v, Less less)
	{
		int top = hole, child = 2 * hole + 2;
		while (child < len)
		{
			if (less(a[first + child], a[first + child - 1])) child--;
			a[first + hole] = a[first + child];
			hole = child;
			child = 2 * (child + 1);
		}
		if (child == len) { a[first + hole] = a[first + child - 1]; hole = child - 1; }
		int up = (hole - 1) / 2;
		while (hole > top && less(a[first + up], v)) { a[first + hole] = a[first + up]; hole = up; up = (hole - 1) / 2; }
		a[first + hole] = v;
	}
	static void Heap(Var[] a, int first, int last, Less less)
	{
		int len = last - first;
		if (len < 2) return;
		for (int p = (len - 2) / 2; p >= 0; p--) Adjust(a, first, p, len, a[first + p], less);
		while (last - first > 1) { last--; Var v = a[last]; a[last] = a[first]; Adjust(a, first, 0, last - first, v, less); }
	}

	// ------------------------------------------------ functions
	public static Var call(Var f, params Var[] a) => f.O_ is Fn n ? n.Call(a) : No(f, "call");
	public static Var callv(Var f, Var a) { var s = a.List; var p = new Var[s.Count]; for (int i = 0; i < p.Length; i++) p[i] = s.At(i); return ((Fn)f.O_).Call(p); }
	public static Var bind(Var f, params Var[] a) => ((Fn)f.O_).Bind(a);
	public static Var call_deferred(Var f, params Var[] a) { var n = (Fn)f.O_; Late.Add(() => n.Call(a)); return default; }
	public static Var is_valid(Var f) => f.O_ is Fn n && n.Valid;
	public static Var is_null(Var f) => !(f.O_ is Fn n && n.Valid);

	// ------------------------------------------------ text
	static string T(in Var v) => v.O_ as string ?? G.Repr(v);
	public static Var length(Var v)
	{
		if (v.O_ is string t) return t.Length;
		if (Flat(v)) return MathF.Sqrt(v.X_ * v.X_ + v.Y_ * v.Y_);
		if (v.K_ == Var.VEC3) return MathF.Sqrt(v.X_ * v.X_ + v.Y_ * v.Y_ + v.Z_ * v.Z_);
		if (v.K_ == Var.VEC4 || v.K_ == Var.QUAT) return MathF.Sqrt(v.X_ * v.X_ + v.Y_ * v.Y_ + v.Z_ * v.Z_ + v.W_ * v.W_);
		return No(v, "length");
	}
	public static Var find(Var v, Var x, Var from = default)
	{
		if (v.O_ is string t) return t.IndexOf(x.Str, Math.Min(t.Length, Math.Max(0, (int)(from.K_ == 0 ? 0 : from.I))), StringComparison.Ordinal);
		return v.List.Find(x, from.K_ == 0 ? 0 : (int)from.I);
	}
	public static Var rfind(Var v, Var x) { if (v.O_ is string t) return t.LastIndexOf(x.Str, StringComparison.Ordinal); for (int i = v.List.Count - 1; i >= 0; i--) if (Var.Eq(v.List.At(i), x)) return i; return -1; }
	public static Var contains(Var v, Var x) => T(v).Contains(x.Str);
	public static Var begins_with(Var v, Var x) => T(v).StartsWith(x.Str, StringComparison.Ordinal);
	public static Var ends_with(Var v, Var x) => T(v).EndsWith(x.Str, StringComparison.Ordinal);
	public static Var to_lower(Var v) => T(v).ToLowerInvariant();
	public static Var to_upper(Var v) => T(v).ToUpperInvariant();
	public static Var capitalize(Var v) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(T(v).Replace('_', ' ').ToLowerInvariant());
	public static Var replace(Var v, Var a, Var b) => a.Str == "" ? v : T(v).Replace(a.Str, b.Str);
	public static Var strip_edges(Var v, Var l = default, Var r = default) { var t = T(v); int a = 0, b = t.Length; if (l.K_ == 0 || l.Ok) while (a < b && t[a] <= 32) a++; if (r.K_ == 0 || r.Ok) while (b > a && t[b - 1] <= 32) b--; return t.Substring(a, b - a); }
	public static Var left(Var v, Var n) { var t = T(v); long k = n.I; if (k < 0) k = Math.Max(0, t.Length + k); return t.Substring(0, (int)Math.Min(k, t.Length)); }
	public static Var right(Var v, Var n) { var t = T(v); long k = n.I; if (k < 0) k = Math.Max(0, t.Length + k); k = Math.Min(k, t.Length); return t.Substring(t.Length - (int)k); }
	public static Var substr(Var v, Var a, Var n = default) { var t = T(v); int i = (int)Math.Max(0, Math.Min(a.I, t.Length)); long k = n.K_ == 0 || n.I < 0 ? t.Length : n.I; return t.Substring(i, (int)Math.Min(k, t.Length - i)); }
	public static Var split(Var v, Var by, Var empty = default, Var max = default)
	{
		var t = T(v);
		var r = new ListS();
		var d = by.K_ == 0 ? "" : by.Str;
		bool keep = empty.K_ == 0 || empty.Ok;
		long limit = max.K_ == 0 ? 0 : max.I;
		if (d == "") { foreach (char c in t) r.Add(c.ToString()); return r; }
		int from = 0;
		for (; ; )
		{
			int end = t.IndexOf(d, from, StringComparison.Ordinal);
			if (end < 0) end = t.Length;
			if (keep || end > from)
			{
				if (limit > 0 && r.Count == limit) { r.Add(t.Substring(from)); break; }
				r.Add(t.Substring(from, end - from));
			}
			if (end == t.Length) break;
			from = end + d.Length;
		}
		return r;
	}
	public static Var get_slice(Var v, Var by, Var i) { var p = T(v).Split(new[] { by.Str }, StringSplitOptions.None); return i.I >= 0 && i.I < p.Length ? p[i.I] : ""; }
	public static Var join(Var v, Var list) { var b = new StringBuilder(); var s = list.List; for (int i = 0; i < s.Count; i++) { if (i > 0) b.Append(T(v)); b.Append(s.At(i).Str); } return b.ToString(); }
	public static Var trim_prefix(Var v, Var p) => T(v).StartsWith(p.Str, StringComparison.Ordinal) ? T(v).Substring(p.Str.Length) : v;
	/// <summary>Letters that a node name must not contain become an underscore.</summary>
	public static Var validate_node_name(Var v) => T(v).Replace('.', '_').Replace(':', '_').Replace('@', '_').Replace('/', '_').Replace('"', '_').Replace('%', '_');
	public static Var trim_suffix(Var v, Var p) => T(v).EndsWith(p.Str, StringComparison.Ordinal) ? T(v).Substring(0, T(v).Length - p.Str.Length) : v;
	public static Var unicode_at(Var v, Var i) => (long)T(v)[(int)i.I];
	public static Var repeat(Var v, Var n) { var b = new StringBuilder(); for (long i = n.I; i > 0; i--) b.Append(T(v)); return b.ToString(); }
	public static Var pad_zeros(Var v, Var n) => T(v).PadLeft((int)n.I, '0');
	public static Var pad_decimals(Var v, Var n) => Text.Fixed(Text.ToFloat(T(v)), (int)n.I);
	public static Var lpad(Var v, Var n) => T(v).PadLeft((int)n.I);
	public static Var rpad(Var v, Var n) => T(v).PadRight((int)n.I);
	public static Var to_int(Var v) => Text.ToInt(T(v));
	public static Var to_float(Var v) => Text.ToFloat(T(v));
	public static Var is_valid_int(Var v) { var t = T(v); int i = t.Length > 0 && (t[0] == '-' || t[0] == '+') ? 1 : 0; if (i == t.Length) return false; for (; i < t.Length; i++) if (t[i] < '0' || t[i] > '9') return false; return true; }
	public static Var is_valid_float(Var v) => double.TryParse(T(v), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _);
	public static Var is_valid_hex_number(Var v, Var prefix = default) { var t = T(v); if (t == "") return false; foreach (char c in t) if (!Uri.IsHexDigit(c)) return false; return true; }
	public static Var hex_to_int(Var v) => Convert.ToInt64(T(v).Replace("0x", ""), 16);
	public static Var nocasecmp_to(Var v, Var x) => (long)Math.Sign(string.CompareOrdinal(T(v).ToUpperInvariant(), x.Str.ToUpperInvariant()));
	public static Var naturalnocasecmp_to(Var v, Var x) => nocasecmp_to(v, x);
	public static Var validate_filename(Var v) { var b = new StringBuilder(T(v).Trim()); foreach (char c in ":/\\?*\"|%<>") b.Replace(c, '_'); return b.ToString(); }
	public static Var get_base_dir(Var v) { var t = T(v).Replace('\\', '/'); int i = t.LastIndexOf('/'); int s = t.IndexOf("://", StringComparison.Ordinal); if (s >= 0 && i <= s + 2) return t.Substring(0, s + 3); return i < 0 ? "" : i == 0 ? "/" : t.Substring(0, i); }
	public static Var get_file(Var v) { var t = T(v).Replace('\\', '/'); return t.Substring(t.LastIndexOf('/') + 1); }
	public static Var get_extension(Var v) { var t = T(v); int i = t.LastIndexOf('.'); return i < 0 || i < t.LastIndexOf('/') ? "" : t.Substring(i + 1); }
	public static Var get_basename(Var v) { var t = T(v); int i = t.LastIndexOf('.'); return i < 0 || i < t.LastIndexOf('/') ? t : t.Substring(0, i); }
	public static Var path_join(Var v, Var x) { var a = T(v); var b = x.Str; if (a == "") return b; return a.EndsWith("/") || b.StartsWith("/") ? a + b : a + "/" + b; }
	public static Var is_absolute_path(Var v) { var t = T(v); return t.StartsWith("/") || t.StartsWith("\\") || t.Contains("://") || t.Length > 2 && t[1] == ':' && (t[2] == '/' || t[2] == '\\'); }
	public static Var to_utf8_buffer(Var v) => new ListB(Encoding.UTF8.GetBytes(T(v)));
	public static Var to_ascii_buffer(Var v) => new ListB(Encoding.ASCII.GetBytes(T(v)));
	public static Var sha256_buffer(Var v) => new ListB(HashingContext.Sha(Encoding.UTF8.GetBytes(T(v))));
	public static Var sha256_text(Var v) => HashingContext.Hex(HashingContext.Sha(Encoding.UTF8.GetBytes(T(v))));
	public static Var uri_encode(Var v) => Uri.EscapeDataString(T(v));
	public static Var c_escape(Var v) => T(v).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
	public static Var xml_escape(Var v) => T(v).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
	public static Var erase(Var v, Var at, Var n) => T(v).Remove((int)at.I, (int)n.I);

	// ------------------------------------------------ vectors
	public static Var length_squared(Var v) => Flat(v) ? v.X_ * v.X_ + v.Y_ * v.Y_ : v.X_ * v.X_ + v.Y_ * v.Y_ + v.Z_ * v.Z_;
	public static Var normalized(Var v)
	{
		if (Flat(v)) { float l = v.X_ * v.X_ + v.Y_ * v.Y_; if (l == 0) return v; l = MathF.Sqrt(l); return Var.V2(v.X_ / l, v.Y_ / l); }
		if (v.K_ == Var.VEC3) return V(Mats.Norm(v.P3));
		if (v.K_ == Var.QUAT) return Mats.NormQuat(v);
		return No(v, "normalized");
	}
	public static Var distance_to(Var v, Var b)
	{
		if (Flat(v)) { float x = v.X_ - b.X_, y = v.Y_ - b.Y_; return MathF.Sqrt(x * x + y * y); }
		if (v.K_ == Var.VEC3) { float x = v.X_ - b.X_, y = v.Y_ - b.Y_, z = v.Z_ - b.Z_; return MathF.Sqrt(x * x + y * y + z * z); }
		if (v.K_ == Var.PLANE) return v.X_ * b.X_ + v.Y_ * b.Y_ + v.Z_ * b.Z_ - v.W_;
		return No(v, "distance_to");
	}
	public static Var distance_squared_to(Var v, Var b)
	{
		if (Flat(v)) { float x = v.X_ - b.X_, y = v.Y_ - b.Y_; return x * x + y * y; }
		if (v.K_ == Var.VEC3) { float x = v.X_ - b.X_, y = v.Y_ - b.Y_, z = v.Z_ - b.Z_; return x * x + y * y + z * z; }
		return No(v, "distance_squared_to");
	}
	public static Var direction_to(Var v, Var b) => Flat(v) ? normalized(Var.V2(b.X_ - v.X_, b.Y_ - v.Y_)) : normalized(Var.V3(b.X_ - v.X_, b.Y_ - v.Y_, b.Z_ - v.Z_));
	public static Var dot(Var v, Var b) => Flat(v) ? v.X_ * b.X_ + v.Y_ * b.Y_ : v.K_ == Var.QUAT || v.K_ == Var.VEC4 ? v.X_ * b.X_ + v.Y_ * b.Y_ + v.Z_ * b.Z_ + v.W_ * b.W_ : v.X_ * b.X_ + v.Y_ * b.Y_ + v.Z_ * b.Z_;
	public static Var cross(Var v, Var b) => Flat(v) ? (Var)(v.X_ * b.Y_ - v.Y_ * b.X_) : V(Mats.Cross(v.P3, b.P3));
	public static Var orthogonal(Var v) => Var.V2(v.Y_, -v.X_);
	public static Var angle(Var v) => MathF.Atan2(v.Y_, v.X_);
	public static Var angle_to(Var v, Var b)
	{
		if (Flat(v)) return MathF.Atan2(v.X_ * b.Y_ - v.Y_ * b.X_, v.X_ * b.X_ + v.Y_ * b.Y_);
		if (v.K_ == Var.QUAT) { float d = F(dot(v, b)); return MathF.Acos(Math.Max(-1, Math.Min(1, d * d * 2 - 1))); }
		F3 c = Mats.Cross(v.P3, b.P3);
		return MathF.Atan2(MathF.Sqrt(Mats.Dot(c, c)), Mats.Dot(v.P3, b.P3));
	}
	public static Var signed_angle_to(Var v, Var b, Var axis) { F3 c = Mats.Cross(v.P3, b.P3); float a = F(angle_to(v, b)); return Mats.Dot(c, axis.P3) < 0 ? -a : a; }
	public static Var angle_to_point(Var v, Var b) => MathF.Atan2(b.Y_ - v.Y_, b.X_ - v.X_);
	public static Var rotated(Var v, Var a)
	{
		if (!Flat(v)) return No(v, "rotated");
		float s = MathF.Sin(F(a)), c = MathF.Cos(F(a));
		return Var.V2(v.X_ * c - v.Y_ * s, v.X_ * s + v.Y_ * c);
	}
	public static Var rotated(Var v, Var axis, Var a)
	{
		if (v.K_ == Var.VEC3) return V(Mats.Turn(Mats.FromQuat(Mats.FromAxis(axis.P3, F(a))).M, v.P3));
		var r = Mats.FromQuat(Mats.FromAxis(axis.P3, F(a)));
		return r * v;
	}
	public static Var rotated_local(Var v, Var axis, Var a) => v * Mats.FromQuat(Mats.FromAxis(axis.P3, F(a)));
	public static Var limit_length(Var v) => limit_length(v, 1.0);
	public static Var limit_length(Var v, Var n)
	{
		float l = F(length(v)), m = F(n);
		if (!(l > 0 && m < l)) return v;
		return Flat(v) ? Var.V2(v.X_ / l * m, v.Y_ / l * m) : Var.V3(v.X_ / l * m, v.Y_ / l * m, v.Z_ / l * m);
	}
	public static Var move_toward(Var v, Var to, Var step)
	{
		Var d = to - v;
		float l = F(length(d)), s = F(step);
		if (l <= s || l < 0.00001f) return to;
		return Flat(v) ? Var.V2(v.X_ + d.X_ / l * s, v.Y_ + d.Y_ / l * s) : Var.V3(v.X_ + d.X_ / l * s, v.Y_ + d.Y_ / l * s, v.Z_ + d.Z_ / l * s);
	}
	public static Var lerp(Var v, Var b, Var w)
	{
		float t = F(w);
		if (v.O_ != null || v.IsNum) return v.IsNum ? G.lerpf(v, b, w) : No(v, "lerp");
		if (v.K_ == Var.VEC2) return Var.V2(v.X_ + t * (b.X_ - v.X_), v.Y_ + t * (b.Y_ - v.Y_));
		return Var.F(v.K_, v.X_ + t * (b.X_ - v.X_), v.Y_ + t * (b.Y_ - v.Y_), v.Z_ + t * (b.Z_ - v.Z_), v.W_ + t * (b.W_ - v.W_));
	}
	public static Var slerp(Var v, Var b, Var w)
	{
		if (v.K_ == Var.QUAT) return Mats.Slerp(v, b, F(w));
		if (v.K_ == Var.BASIS) return Mats.Blend(v, b, F(w));
		float a = F(length(v)), c = F(length(b));
		if (a == 0 || c == 0) return lerp(v, b, w);
		float l = a + (c - a) * F(w), g = F(angle_to(v, b));
		if (Flat(v)) { Var r = rotated(v, g * F(w)); return r * (double)(l / a); }
		F3 axis = Mats.Cross(v.P3, b.P3);
		if (Mats.Dot(axis, axis) == 0) return lerp(v, b, w);
		return rotated(v, V(Mats.Norm(axis)), g * F(w)) * (double)(l / a);
	}
	public static Var cubic_interpolate(Var v, Var b, Var pre, Var post, Var w)
	{
		float t = F(w);
		float C(float a, float c, float p, float q) => 0.5f * (a * 2 + (-p + c) * t + (2 * p - 5 * a + 4 * c - q) * (t * t) + (-p + 3 * a - 3 * c + q) * (t * t * t));
		return Var.F(v.K_, C(v.X_, b.X_, pre.X_, post.X_), C(v.Y_, b.Y_, pre.Y_, post.Y_), C(v.Z_, b.Z_, pre.Z_, post.Z_), C(v.W_, b.W_, pre.W_, post.W_));
	}
	public static Var bezier_interpolate(Var v, Var a, Var b, Var e, Var w)
	{
		float t = F(w), o = 1 - t, x = o * o * o, y = 3 * o * o * t, z = 3 * o * t * t, q = t * t * t;
		return Var.F(v.K_, v.X_ * x + a.X_ * y + b.X_ * z + e.X_ * q, v.Y_ * x + a.Y_ * y + b.Y_ * z + e.Y_ * q, v.Z_ * x + a.Z_ * y + b.Z_ * z + e.Z_ * q);
	}
	public static Var slide(Var v, Var n) => v - n * dot(v, n);
	public static Var reflect(Var v, Var n) => 2.0 * n * dot(v, n) - v;
	public static Var bounce(Var v, Var n) => -reflect(v, n);
	public static Var project(Var v, Var b) => b * (dot(v, b) / length_squared(b));
	public static Var abs(Var v) => (v.K_ == Var.RECT2 || v.K_ == Var.RECT2I) ? Var.F(Var.RECT2, v.X_ + Math.Min(v.Z_, 0), v.Y_ + Math.Min(v.W_, 0), Math.Abs(v.Z_), Math.Abs(v.W_)) : G.abs(v);
	public static Var floor(Var v) => G.floor(v);
	public static Var ceil(Var v) => G.ceil(v);
	public static Var round(Var v) => G.round(v);
	public static Var sign(Var v) => Var.F(v.K_, Math.Sign(v.X_), Math.Sign(v.Y_), Math.Sign(v.Z_), Math.Sign(v.W_));
	public static Var snapped(Var v, Var s) { float S(float a, float b) => b != 0 ? MathF.Floor(a / b + 0.5f) * b : a; return s.IsNum ? Var.F(v.K_, S(v.X_, F(s)), S(v.Y_, F(s)), S(v.Z_, F(s))) : Var.F(v.K_, S(v.X_, s.X_), S(v.Y_, s.Y_), S(v.Z_, s.Z_)); }
	public static Var max(Var v, Var b) => Var.F(v.K_, Math.Max(v.X_, b.X_), Math.Max(v.Y_, b.Y_), Math.Max(v.Z_, b.Z_), Math.Max(v.W_, b.W_));
	public static Var min(Var v, Var b) => Var.F(v.K_, Math.Min(v.X_, b.X_), Math.Min(v.Y_, b.Y_), Math.Min(v.Z_, b.Z_), Math.Min(v.W_, b.W_));
	public static Var clamp(Var v, Var a, Var b) => min(max(v, a), b);
	public static Var clamp(Var v) => clamp(v, Var.F(v.K_, 0, 0), Var.F(v.K_, 1, 1, 1, 1));
	public static Var aspect(Var v) => v.X_ / v.Y_;
	public static Var max_axis_index(Var v) => Flat(v) ? v.X_ < v.Y_ ? 1 : 0 : v.X_ < v.Y_ ? v.Y_ < v.Z_ ? 2 : 1 : v.X_ < v.Z_ ? 2 : 0;
	public static Var is_finite(Var v) => float.IsFinite(v.X_) && float.IsFinite(v.Y_) && float.IsFinite(v.Z_) && float.IsFinite(v.W_);
	public static Var is_zero_approx(Var v) => Math.Abs(v.X_) < 0.00001f && Math.Abs(v.Y_) < 0.00001f && Math.Abs(v.Z_) < 0.00001f && Math.Abs(v.W_) < 0.00001f;
	public static Var is_normalized(Var v) => Math.Abs(v.X_ * v.X_ + v.Y_ * v.Y_ + v.Z_ * v.Z_ + v.W_ * v.W_ - 1) < 0.001f;
	public static Var is_equal_approx(Var a, Var b)
	{
		if (a.K_ != b.K_) return false;
		if (a.O_ is float[] m) { for (int i = 0; i < m.Length; i++) if (!G.Near(m[i], b.M[i])) return false; return true; }
		return G.Near(a.X_, b.X_) && G.Near(a.Y_, b.Y_) && G.Near(a.Z_, b.Z_) && G.Near(a.W_, b.W_);
	}

	// ------------------------------------------------ colours
	public static Var darkened(Var c, Var a) { float k = 1 - F(a); return Var.Col(c.X_ * k, c.Y_ * k, c.Z_ * k, c.W_); }
	public static Var lightened(Var c, Var a) { float k = F(a); return Var.Col(c.X_ + (1 - c.X_) * k, c.Y_ + (1 - c.Y_) * k, c.Z_ + (1 - c.Z_) * k, c.W_); }
	public static Var srgb_to_linear(Var c) => Var.Col(Color.ToLinear(c.X_), Color.ToLinear(c.Y_), Color.ToLinear(c.Z_), c.W_);
	public static Var linear_to_srgb(Var c) => Var.Col(Color.ToSrgb(c.X_), Color.ToSrgb(c.Y_), Color.ToSrgb(c.Z_), c.W_);
	public static Var get_luminance(Var c) => 0.2126f * c.X_ + 0.7152f * c.Y_ + 0.0722f * c.Z_;
	public static Var blend(Var c, Var o) { float s = 1 - o.W_, a = c.W_ * s + o.W_; return a == 0 ? Var.Col(0, 0, 0, 0) : Var.Col((c.X_ * c.W_ * s + o.X_ * o.W_) / a, (c.Y_ * c.W_ * s + o.Y_ * o.W_) / a, (c.Z_ * c.W_ * s + o.Z_ * o.W_) / a, a); }
	public static Var to_html(Var c, Var alpha = default) { string H(float v) => ((int)Math.Max(0, Math.Min(255, Math.Round(v * 255)))).ToString("x2"); var s = H(c.X_) + H(c.Y_) + H(c.Z_); return alpha.K_ == 0 || alpha.Ok ? s + H(c.W_) : s; }

	// ------------------------------------------------ rectangles and boxes
	public static Var has_point(Var r, Var p)
	{
		if ((r.K_ == Var.RECT2 || r.K_ == Var.RECT2I)) return p.X_ >= r.X_ && p.Y_ >= r.Y_ && p.X_ < r.X_ + r.Z_ && p.Y_ < r.Y_ + r.W_;
		if (r.K_ == Var.AABB) { var m = r.M; return p.X_ >= m[0] && p.Y_ >= m[1] && p.Z_ >= m[2] && p.X_ <= m[0] + m[3] && p.Y_ <= m[1] + m[4] && p.Z_ <= m[2] + m[5]; }
		return No(r, "has_point");
	}
	public static Var grow(Var r, Var by)
	{
		float g = F(by);
		if (r.K_ == Var.AABB) { var m = r.M; return Var.Box(Var.AABB, new[] { m[0] - g, m[1] - g, m[2] - g, m[3] + 2 * g, m[4] + 2 * g, m[5] + 2 * g }); }
		return Var.F(Var.RECT2, r.X_ - g, r.Y_ - g, r.Z_ + g * 2, r.W_ + g * 2);
	}
	public static Var grow_individual(Var r, Var a, Var b, Var c, Var d) => Var.F(Var.RECT2, r.X_ - F(a), r.Y_ - F(b), r.Z_ + F(a) + F(c), r.W_ + F(b) + F(d));
	public static Var get_center(Var r) => r.K_ == Var.AABB ? Var.V3(r.M[0] + r.M[3] * .5f, r.M[1] + r.M[4] * .5f, r.M[2] + r.M[5] * .5f) : Var.V2(r.X_ + r.Z_ * 0.5f, r.Y_ + r.W_ * 0.5f);
	public static Var intersects(Var r, Var b)
	{
		if (r.K_ == Var.AABB) { float[] m = r.M, n = b.M; return m[0] < n[0] + n[3] && m[0] + m[3] > n[0] && m[1] < n[1] + n[4] && m[1] + m[4] > n[1] && m[2] < n[2] + n[5] && m[2] + m[5] > n[2]; }
		return r.X_ < b.X_ + b.Z_ && r.X_ + r.Z_ > b.X_ && r.Y_ < b.Y_ + b.W_ && r.Y_ + r.W_ > b.Y_;
	}
	public static Var intersection(Var r, Var b)
	{
		if (!intersects(r, b).Ok) return Var.F(Var.RECT2, 0, 0);
		float x = Math.Max(r.X_, b.X_), y = Math.Max(r.Y_, b.Y_);
		return Var.F(Var.RECT2, x, y, Math.Min(r.X_ + r.Z_, b.X_ + b.Z_) - x, Math.Min(r.Y_ + r.W_, b.Y_ + b.W_) - y);
	}
	public static Var encloses(Var r, Var b) => b.X_ >= r.X_ && b.Y_ >= r.Y_ && b.X_ + b.Z_ <= r.X_ + r.Z_ && b.Y_ + b.W_ <= r.Y_ + r.W_;
	public static Var expand(Var r, Var p)
	{
		if (r.K_ == Var.AABB) { var m = r.M; float a = Math.Min(m[0], p.X_), b = Math.Min(m[1], p.Y_), c = Math.Min(m[2], p.Z_); return Var.Box(Var.AABB, new[] { a, b, c, Math.Max(m[0] + m[3], p.X_) - a, Math.Max(m[1] + m[4], p.Y_) - b, Math.Max(m[2] + m[5], p.Z_) - c }); }
		float x = Math.Min(r.X_, p.X_), y = Math.Min(r.Y_, p.Y_);
		return Var.F(Var.RECT2, x, y, Math.Max(r.X_ + r.Z_, p.X_) - x, Math.Max(r.Y_ + r.W_, p.Y_) - y);
	}
	public static Var merge(Var v, Var x)
	{
		if (v.O_ is Dict) return merge(v, x, default);
		if (v.K_ == Var.AABB) return expand(expand(v, Var.V3(x.M[0], x.M[1], x.M[2])), Var.V3(x.M[0] + x.M[3], x.M[1] + x.M[4], x.M[2] + x.M[5]));
		return expand(expand(v, Var.V2(x.X_, x.Y_)), Var.V2(x.X_ + x.Z_, x.Y_ + x.W_));
	}
	public static Var get_area(Var r) => r.Z_ * r.W_;
	public static Var has_area(Var r) => r.Z_ > 0 && r.W_ > 0;
	public static Var get_longest_axis_size(Var r) => Math.Max(r.M[3], Math.Max(r.M[4], r.M[5]));

	// ------------------------------------------------ transforms
	public static Var inverse(Var v) => v.K_ == Var.QUAT ? Var.F(Var.QUAT, -v.X_, -v.Y_, -v.Z_, v.W_) : Mats.Invert(v, v.K_ == Var.BASIS);
	public static Var affine_inverse(Var v) => Mats.Invert(v, true);
	public static Var transposed(Var v) => Var.Box(Var.BASIS, Mats.Flip(v.M));
	public static Var orthonormalized(Var v) => v.K_ == Var.BASIS ? Mats.Ortho(v) : Mats.Place(Mats.Ortho(v), Mats.Origin(v));
	public static Var determinant(Var v) => Mats.Det(v.M);
	public static Var scaled(Var v, Var s) => Mats.ScaleRows(v, s.P3);
	public static Var scaled_local(Var v, Var s) => Mats.ScaleColumns(v, s.P3);
	public static Var translated(Var v, Var o) { F3 p = Mats.Origin(v); return Mats.Place(Mats.BasisOf(v), new F3(p.x + o.X_, p.y + o.Y_, p.z + o.Z_)); }
	public static Var translated_local(Var v, Var o) => Mats.Place(Mats.BasisOf(v), Mats.Apply(v.M, o.P3));
	public static Var get_scale(Var v) => V(Mats.Size(v.M));
	public static Var get_euler(Var v) => v.K_ == Var.QUAT ? Mats.Euler(Mats.FromQuat(v)) : Mats.Euler(v);
	public static Var get_rotation_quaternion(Var v) => Mats.ToQuat(v);
	public static Var get_axis(Var v) { float w = 1 - v.W_ * v.W_; if (Math.Abs(v.W_) > 1 - 0.00001f) return Var.V3(v.X_, v.Y_, v.Z_); float r = 1 / MathF.Sqrt(w); return Var.V3(v.X_ * r, v.Y_ * r, v.Z_ * r); }
	public static Var get_angle(Var v) => 2 * MathF.Acos(Math.Max(-1, Math.Min(1, v.W_)));
	public static Var interpolate_with(Var v, Var b, Var w) => Mats.Blend(v, b, F(w));
	public static Var looking_at(Var v, Var to) => looking_at(v, to, Vector3.UP);
	public static Var looking_at(Var v, Var to, Var up) { F3 o = Mats.Origin(v); return Mats.Place(Mats.Look(new F3(to.X_ - o.x, to.Y_ - o.y, to.Z_ - o.z), up.P3, false), o); }

	// ------------------------------------------------ bytes
	static byte[] B(in Var v) => ((ListB)v.O_).a;
	static void Put(in Var v, in Var at, ulong x, int n) { var b = B(v); int i = (int)at.I; if (i < 0 || i + n > v.List.Count) { G.Fault("encode outside of the buffer"); return; } for (int k = 0; k < n; k++) b[i + k] = (byte)(x >> k * 8); }
	static ulong Take(in Var v, in Var at, int n) { var b = B(v); int i = (int)at.I; if (i < 0 || i + n > v.List.Count) { G.Fault("decode outside of the buffer"); return 0; } ulong r = 0; for (int k = 0; k < n; k++) r |= (ulong)b[i + k] << k * 8; return r; }
	public static Var encode_u8(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 1); return default; }
	public static Var encode_s8(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 1); return default; }
	public static Var encode_u16(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 2); return default; }
	public static Var encode_s16(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 2); return default; }
	public static Var encode_u32(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 4); return default; }
	public static Var encode_s32(Var v, Var at, Var x) { Put(v, at, (ulong)x.I, 4); return default; }
	public static Var encode_float(Var v, Var at, Var x) { Put(v, at, BitConverter.ToUInt32(BitConverter.GetBytes((float)x.R), 0), 4); return default; }
	public static Var encode_half(Var v, Var at, Var x) { Put(v, at, Half((float)x.R), 2); return default; }
	public static Var decode_u8(Var v, Var at) => (long)Take(v, at, 1);
	public static Var decode_s8(Var v, Var at) => (long)(sbyte)Take(v, at, 1);
	public static Var decode_u16(Var v, Var at) => (long)Take(v, at, 2);
	public static Var decode_s16(Var v, Var at) => (long)(short)Take(v, at, 2);
	public static Var decode_u32(Var v, Var at) => (long)Take(v, at, 4);
	public static Var decode_s32(Var v, Var at) => (long)(int)Take(v, at, 4);
	public static Var decode_float(Var v, Var at) => BitConverter.ToSingle(BitConverter.GetBytes((uint)Take(v, at, 4)), 0);
	public static Var decode_half(Var v, Var at) => Whole((ushort)Take(v, at, 2));
	static uint Half(float f)
	{
		uint x = BitConverter.ToUInt32(BitConverter.GetBytes(f), 0), sign = x >> 31, m = x & 0x7fffff, e = x & 0x7f800000;
		if (e >= 0x47800000) return sign << 15 | 0x1f << 10 | (m != 0 && e == 0x7f800000 ? 0x3ffu : 0);
		if (e <= 0x38000000) return 0;
		return sign << 15 | (e - 0x38000000) >> 13 | m >> 13;
	}
	static float Whole(ushort h)
	{
		int s = h >> 15, e = h >> 10 & 31, m = h & 1023;
		float v = e == 0 ? m * 5.9604644775390625e-8f : e == 31 ? m != 0 ? float.NaN : float.PositiveInfinity : (float)((1 + m / 1024.0) * Math.Pow(2, e - 15));
		return s != 0 ? -v : v;
	}
	public static Var hex_encode(Var v) => HashingContext.Hex(((ListB)v.O_).Exact());
	public static Var get_string_from_utf8(Var v) { var b = B(v); int n = Array.IndexOf(b, (byte)0, 0, v.List.Count); return Encoding.UTF8.GetString(b, 0, n < 0 ? v.List.Count : n); }
	public static Var get_string_from_ascii(Var v) { var b = B(v); int n = Array.IndexOf(b, (byte)0, 0, v.List.Count); return Encoding.ASCII.GetString(b, 0, n < 0 ? v.List.Count : n); }
	public static Var compress(Var v, Var mode = default) => new ListB(Squeeze.Pack(((ListB)v.O_).Exact()));
	public static Var decompress(Var v, Var size, Var mode = default) => new ListB(Squeeze.Unpack(((ListB)v.O_).Exact(), (int)size.I));
	public static Var to_float32_array(Var v) { var r = new ListF(); r.Resize(v.List.Count / 4); Buffer.BlockCopy(B(v), 0, r.a, 0, r.Count * 4); return r; }
	public static Var to_byte_array(Var v)
	{
		if (v.O_ is ListF f) { var r = new byte[f.Count * 4]; Buffer.BlockCopy(f.a, 0, r, 0, r.Length); return new ListB(r); }
		if (v.O_ is ListI q) { var r = new byte[q.Count * 4]; Buffer.BlockCopy(q.a, 0, r, 0, r.Length); return new ListB(r); }
		return No(v, "to_byte_array");
	}
}
}
