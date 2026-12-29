using System;
using System.Collections.Generic;
using System.IO;

namespace TidesRuntime
{
/// <summary>Reads TrueType outlines, widths and pair spacing.</summary>
public sealed class Letters
{
	readonly byte[] b;
	readonly Dictionary<string, int> at = new Dictionary<string, int>();
	readonly int unit, wide, metrics;
	public readonly float Ascent, Descent;
	readonly Dictionary<int, int> map = new Dictionary<int, int>();
	readonly Dictionary<long, float> pairs = new Dictionary<long, float>();
	readonly List<int> kernTables = new List<int>();

	int U16(int p) => b[p] << 8 | b[p + 1];
	int S16(int p) => (short)(b[p] << 8 | b[p + 1]);
	int U32(int p) => b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3];

	public Letters(byte[] data)
	{
		b = data;
		for (int i = 0, n = U16(4); i < n; i++) at[System.Text.Encoding.ASCII.GetString(b, 12 + i * 16, 4)] = U32(20 + i * 16);
		unit = U16(at["head"] + 18);
		wide = U16(at["head"] + 50);
		metrics = U16(at["hhea"] + 34);
		Ascent = (float)S16(at["hhea"] + 4) / unit;
		Descent = -(float)S16(at["hhea"] + 6) / unit;
		Characters();
		if (at.ContainsKey("GPOS")) Spacing(at["GPOS"]);
	}

	void Characters()
	{
		int c = at["cmap"], best = 0;
		for (int i = 0, n = U16(c + 2); i < n; i++)
		{
			int t = c + U32(c + 8 + i * 8), f = U16(t);
			if (f == 12 || f == 4 && (best == 0 || U16(best) != 12)) best = t;
		}
		if (best == 0) return;
		if (U16(best) == 12)
		{
			for (int i = 0, n = U32(best + 12); i < n; i++) { int g = best + 16 + i * 12, first = U32(g), last = U32(g + 4), id = U32(g + 8); for (int k = first; k <= last; k++) map[k] = id + k - first; }
			return;
		}
		int s = U16(best + 6) / 2;
		for (int i = 0; i < s; i++)
		{
			int end = U16(best + 14 + i * 2), start = U16(best + 16 + s * 2 + i * 2), delta = S16(best + 16 + s * 4 + i * 2), where = best + 16 + s * 6 + i * 2, off = U16(where);
			for (int k = start; k <= end && k < 0xFFFF; k++)
			{
				int id = off == 0 ? k + delta : U16(where + off + (k - start) * 2);
				if (off != 0 && id != 0) id += delta;
				map[k] = id & 0xFFFF;
			}
		}
	}

	/// <summary>Remembers the pair tables of the kerning feature.</summary>
	void Spacing(int g)
	{
		int features = g + U16(g + 6), lookups = g + U16(g + 8);
		var use = new HashSet<int>();
		for (int i = 0, n = U16(features); i < n; i++)
		{
			int r = features + 2 + i * 6;
			if (b[r] != 'k' || b[r + 1] != 'e' || b[r + 2] != 'r' || b[r + 3] != 'n') continue;
			int f = features + U16(r + 4);
			for (int k = 0, m = U16(f + 2); k < m; k++) use.Add(U16(f + 4 + k * 2));
		}
		foreach (int i in use)
		{
			int l = lookups + U16(lookups + 2 + i * 2), kind = U16(l);
			for (int k = 0, n = U16(l + 4); k < n; k++)
			{
				int t = l + U16(l + 6 + k * 2);
				if (kind == 9) { if (U16(t + 2) != 2) continue; t += U32(t + 4); }
				else if (kind != 2) continue;
				kernTables.Add(t);
			}
		}
	}
	int Covered(int c, int glyph)
	{
		int n = U16(c + 2), lo = 0, hi = n - 1;
		bool list = U16(c) == 1;
		while (lo <= hi)
		{
			int m = (lo + hi) / 2, p = c + 4 + m * (list ? 2 : 6), first = U16(p), last = list ? first : U16(p + 2);
			if (glyph < first) hi = m - 1;
			else if (glyph > last) lo = m + 1;
			else return list ? m : U16(p + 4) + glyph - first;
		}
		return -1;
	}
	int Group(int c, int glyph)
	{
		if (U16(c) == 1) { int i = glyph - U16(c + 2); return i >= 0 && i < U16(c + 4) ? U16(c + 6 + i * 2) : 0; }
		int lo = 0, hi = U16(c + 2) - 1;
		while (lo <= hi)
		{
			int m = (lo + hi) / 2, p = c + 4 + m * 6;
			if (glyph < U16(p)) hi = m - 1;
			else if (glyph > U16(p + 2)) lo = m + 1;
			else return U16(p + 4);
		}
		return 0;
	}
	static int Bits(int v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }
	/// <summary>Extra space between two glyphs in em.</summary>
	public float Pair(int a, int c)
	{
		if (a == 0 || c == 0 || kernTables.Count == 0) return 0;
		long key = (long)a << 32 | (uint)c;
		lock (pairs) if (pairs.TryGetValue(key, out float v)) return v;
		float r = 0;
		foreach (int t in kernTables)
		{
			int i = Covered(t + U16(t + 2), a);
			if (i < 0) continue;
			int f1 = U16(t + 4), f2 = U16(t + 6), s1 = Bits(f1) * 2, s2 = Bits(f2) * 2, skip = Bits(f1 & 3) * 2;
			if (U16(t) == 1)
			{
				int set = t + U16(t + 10 + i * 2), n = U16(set);
				bool found = false;
				for (int k = 0; k < n; k++)
				{
					int p = set + 2 + k * (2 + s1 + s2);
					if (U16(p) != c) continue;
					r = (f1 & 4) != 0 ? (float)S16(p + 2 + skip) / unit : 0;
					found = true;
					break;
				}
				if (found) break;
			}
			else
			{
				int x = Group(t + U16(t + 8), a), y = Group(t + U16(t + 10), c), p = t + 16 + (x * U16(t + 14) + y) * (s1 + s2);
				r = (f1 & 4) != 0 ? (float)S16(p + skip) / unit : 0;
				if (r != 0 || y != 0) break;
			}
		}
		lock (pairs) pairs[key] = r;
		return r;
	}
	public int Glyph(int code) => map.TryGetValue(code, out int g) ? g : 0;
	/// <summary>Sign at place i. Signs like small pictures take two places. A half left alone, for example after shortening a text, counts as a sign of its own.</summary>
	internal static int Code(string s, ref int i) => char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]) ? char.ConvertToUtf32(s[i], s[++i]) : s[i];
	/// <summary>Width of a glyph in em.</summary>
	public float Advance(int g) => (float)U16(at["hmtx"] + Math.Min(g, metrics - 1) * 4) / unit;

	void Outline(int g, float a, float c, float d, float e, float x, float y, List<F4> lines, int depth)
	{
		int loca = at["loca"], from = wide == 0 ? U16(loca + g * 2) * 2 : U32(loca + g * 4), to = wide == 0 ? U16(loca + g * 2 + 2) * 2 : U32(loca + g * 4 + 4);
		if (to <= from || depth > 5) return;
		int p = at["glyf"] + from, n = S16(p);
		p += 10;
		if (n < 0)
		{
			for (int flags = 32; (flags & 32) != 0;)
			{
				flags = U16(p);
				int part = U16(p + 2);
				p += 4;
				float dx, dy, m0 = 1, m1 = 0, m2 = 0, m3 = 1;
				if ((flags & 1) != 0) { dx = S16(p); dy = S16(p + 2); p += 4; } else { dx = (sbyte)b[p]; dy = (sbyte)b[p + 1]; p += 2; }
				if ((flags & 2) == 0) dx = dy = 0;
				if ((flags & 8) != 0) { m0 = m3 = S16(p) / 16384f; p += 2; }
				else if ((flags & 64) != 0) { m0 = S16(p) / 16384f; m3 = S16(p + 2) / 16384f; p += 4; }
				else if ((flags & 128) != 0) { m0 = S16(p) / 16384f; m1 = S16(p + 2) / 16384f; m2 = S16(p + 4) / 16384f; m3 = S16(p + 6) / 16384f; p += 8; }
				Outline(part, a * m0 + c * m1, a * m2 + c * m3, d * m0 + e * m1, d * m2 + e * m3, a * dx + c * dy + x, d * dx + e * dy + y, lines, depth + 1);
			}
			return;
		}
		var ends = new int[n];
		for (int i = 0; i < n; i++, p += 2) ends[i] = U16(p);
		p += 2 + U16(p);
		int count = n == 0 ? 0 : ends[n - 1] + 1;
		var flag = new byte[count];
		for (int i = 0; i < count;) { byte f = b[p++]; flag[i++] = f; if ((f & 8) != 0) for (int r = b[p++]; r > 0; r--) flag[i++] = f; }
		var xs = new float[count];
		var ys = new float[count];
		int v = 0;
		for (int i = 0; i < count; i++) { if ((flag[i] & 2) != 0) { v += (flag[i] & 16) != 0 ? b[p] : -b[p]; p++; } else if ((flag[i] & 16) == 0) { v += S16(p); p += 2; } xs[i] = v; }
		v = 0;
		for (int i = 0; i < count; i++) { if ((flag[i] & 4) != 0) { v += (flag[i] & 32) != 0 ? b[p] : -b[p]; p++; } else if ((flag[i] & 32) == 0) { v += S16(p); p += 2; } ys[i] = v; }
		for (int i = 0; i < count; i++) { float q = xs[i], w = ys[i]; xs[i] = a * q + c * w + x; ys[i] = d * q + e * w + y; }
		for (int k = 0, first = 0; k < n; first = ends[k] + 1, k++)
		{
			int len = ends[k] - first + 1;
			if (len < 2) continue;
			bool On(int i) => (flag[first + i % len] & 1) != 0;
			F2 P(int i) => new F2(xs[first + i % len], ys[first + i % len]);
			F2 Mid(F2 q, F2 w) => new F2((q.x + w.x) / 2, (q.y + w.y) / 2);
			int start = 0;
			while (start < len && !On(start)) start++;
			F2 pen = start < len ? P(start) : Mid(P(0), P(len - 1));
			if (start == len) start = -1;
			F2 home = pen;
			for (int i = 1; i <= len; i++)
			{
				int j = start + i;
				if (On(j)) { var q = P(j); lines.Add(new F4(pen.x, pen.y, q.x, q.y)); pen = q; continue; }
				F2 m = P(j), end = i == len ? home : On(j + 1) ? P(j + 1) : Mid(m, P(j + 1));
				float bend = Math.Abs(pen.x - 2 * m.x + end.x) + Math.Abs(pen.y - 2 * m.y + end.y);
				int steps = Math.Max(1, Math.Min(12, (int)MathF.Ceiling(MathF.Sqrt(bend) * 1.4f)));
				F2 s = pen;
				for (int t = 1; t <= steps; t++)
				{
					float u = (float)t / steps, w = 1 - u;
					var q = new F2(w * w * s.x + 2 * w * u * m.x + u * u * end.x, w * w * s.y + 2 * w * u * m.y + u * u * end.y);
					lines.Add(new F4(pen.x, pen.y, q.x, q.y));
					pen = q;
				}
				if (i < len && On(j + 1)) i++;
			}
		}
	}

	/// <summary>Draws a glyph as coverage values. left and top give the corner relative to the pen, top upwards.</summary>
	public byte[] Paint(int g, float size, float shift, int border, out int w, out int h, out int left, out int top)
	{
		var lines = new List<F4>();
		float s = size / unit;
		Outline(g, s, 0, 0, s, shift, 0, lines, 0);
		w = h = left = top = 0;
		if (lines.Count == 0) return null;
		float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
		foreach (var l in lines) { x0 = Math.Min(x0, l.x); x1 = Math.Max(x1, l.x); y0 = Math.Min(y0, l.y); y1 = Math.Max(y1, l.y); }
		left = (int)MathF.Floor(x0) - border;
		top = (int)MathF.Ceiling(y1) + border;
		w = (int)MathF.Ceiling(x1) - left + border + 1;
		h = top - (int)MathF.Floor(y0) + border;
		var sum = new float[w * h + 2];
		foreach (var l in lines) Edge(sum, w, l.x - left, top - l.y, l.z - left, top - l.w);
		var r = new byte[w * h];
		for (int y = 0; y < h; y++)
		{
			float a = 0;
			for (int x = 0; x < w; x++) { a += sum[y * w + x]; r[y * w + x] = (byte)Math.Min(255, Math.Abs(a) * 255 + .5f); }
		}
		return border > 0 ? Grow(r, w, h, border) : r;
	}
	/// <summary>Adds one edge to the running sums: exact covered area per pixel.</summary>
	static void Edge(float[] sum, int w, float x0, float y0, float x1, float y1)
	{
		if (y0 == y1) return;
		float dir = 1;
		if (y0 > y1) { (x0, x1) = (x1, x0); (y0, y1) = (y1, y0); dir = -1; }
		float slope = (x1 - x0) / (y1 - y0), x = x0;
		for (int y = (int)y0; y < MathF.Ceiling(y1); y++)
		{
			int row = y * w;
			float dy = Math.Min(y + 1, y1) - Math.Max(y, y0), next = x + slope * dy, d = dy * dir;
			float a = Math.Min(x, next), c = Math.Max(x, next);
			x = next;
			int ia = (int)a, ic = (int)MathF.Ceiling(c);
			if (ic <= ia + 1)
			{
				float m = (a + c) * .5f - ia;
				sum[row + ia] += d - d * m;
				sum[row + ia + 1] += d * m;
				continue;
			}
			float s = 1 / (c - a), f = a - ia, first = .5f * s * (1 - f) * (1 - f), g = c - ic + 1, last = .5f * s * g * g;
			sum[row + ia] += d * first;
			if (ic == ia + 2) sum[row + ia + 1] += d * (1 - first - last);
			else
			{
				float q = s * (1.5f - f);
				sum[row + ia + 1] += d * (q - first);
				for (int i = ia + 2; i < ic - 1; i++) sum[row + i] += d * s;
				float t = q + (ic - ia - 3) * s;
				sum[row + ic - 1] += d * (1 - t - last);
			}
			if (ic < w) sum[row + ic] += d * last;
		}
	}
	static byte[] Grow(byte[] a, int w, int h, int r)
	{
		var o = new byte[a.Length];
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
		{
			int best = 0;
			for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++)
			{
				int u = x + i, v = y + j;
				if (u < 0 || v < 0 || u >= w || v >= h) continue;
				float k = Math.Min(1, r + .5f - MathF.Sqrt(i * i + j * j));
				if (k > 0) best = Math.Max(best, (int)(a[v * w + u] * k));
			}
			o[y * w + x] = (byte)best;
		}
		return o;
	}
}

/// <summary>Picture with all letters in use. The first pixels are solid and serve plain shapes.</summary>
public static class Atlas
{
	public const int Size = 2048;
	public static readonly byte[] Pixels = new byte[Size * Size];
	/// <summary>Grows with every new letter; Round grows when the picture was cleared.</summary>
	public static int Version, Round;
	static int x, y, row;
	public struct Cell { public float u0, v0, u1, v1; public int w, h, left, top; public bool any; }
	static readonly Dictionary<(Letters, int, int, int, int), Cell> cells = new Dictionary<(Letters, int, int, int, int), Cell>();
	static Atlas() { Clear(); }
	static void Clear()
	{
		Array.Clear(Pixels, 0, Pixels.Length);
		cells.Clear();
		for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) Pixels[j * Size + i] = 255;
		x = 6; y = 0; row = 6;
		Version++;
	}
	/// <summary>Letter in quarter pixel steps; size in quarter pixels.</summary>
	public static Cell Of(Letters f, int glyph, int size4, int shift, int border = 0)
	{
		var key = (f, glyph, size4, shift, border);
		if (cells.TryGetValue(key, out var c)) return c;
		var p = f.Paint(glyph, size4 * .25f, shift * .25f, border, out int w, out int h, out int left, out int top);
		if (p != null)
		{
			if (x + w + 2 > Size) { x = 0; y += row; row = 0; }
			if (y + h + 2 > Size) { Clear(); Round++; }
			for (int j = 0; j < h; j++) Buffer.BlockCopy(p, j * w, Pixels, (y + 1 + j) * Size + x + 1, w);
			c = new Cell { any = true, w = w, h = h, left = left, top = top, u0 = (x + 1f) / Size, v0 = (y + 1f) / Size, u1 = (x + 1f + w) / Size, v1 = (y + 1f + h) / Size };
			x += w + 2;
			row = Math.Max(row, h + 2);
			Version++;
		}
		cells[key] = c;
		return c;
	}
}

public class Font : Resource
{
	internal virtual Letters Face => null;
	internal virtual float Extra => 0;
	public Var get_ascent() => get_ascent(16);
	public Var get_ascent(Var size) => (double)MathF.Ceiling(Face.Ascent * size.S);
	public Var get_descent() => get_descent(16);
	public Var get_descent(Var size) => (double)MathF.Ceiling(Face.Descent * size.S);
	public Var get_height(Var size) => get_ascent(size) + get_descent(size);
	/// <summary>Width of a line of text.</summary>
	internal float Width(string s, float size)
	{
		var f = Face;
		float x = 0;
		int last = 0;
		for (int i = 0; i < s.Length; i++)
		{
			int g = f.Glyph(Letters.Code(s, ref i));
			x += (f.Pair(last, g) + f.Advance(g)) * size + Extra;
			last = g;
		}
		return x;
	}
	public Var get_string_size(Var s) => get_string_size(s, 0, -1, 16);
	public Var get_string_size(Var s, Var align) => get_string_size(s, align, -1, 16);
	public Var get_string_size(Var s, Var align, Var width) => get_string_size(s, align, width, 16);
	public Var get_string_size(Var s, Var align, Var width, Var size) => Var.V2(Width(s.Str, size.S), get_height(size).S);
	/// <summary>Breaks a text into lines at spaces.</summary>
	internal List<string> Wrap(string text, float size, float width)
	{
		var r = new List<string>();
		foreach (var para in text.Split('\n'))
		{
			string line = "";
			bool first = true;
			foreach (var word in para.Split(' '))
			{
				string next = first ? word : line + " " + word;
				first = false;
				if (line != "" && Width(next, size) > width) { r.Add(line); next = word; }
				while (next.Length > 1 && Width(next, size) > width)
				{
					int n = next.Length - 1;
					while (n > 1 && Width(next.Substring(0, n), size) > width) n--;
					r.Add(next.Substring(0, n));
					next = next.Substring(n);
				}
				line = next;
			}
			r.Add(line);
		}
		return r;
	}
	public Var get_multiline_string_size(Var s, Var align, Var width, Var size)
	{
		var l = Wrap(s.Str, size.S, width.R < 0 ? 1e9f : width.S);
		float w = 0;
		foreach (var t in l) w = Math.Max(w, Width(t, size.S));
		return Var.V2(w, l.Count * get_height(size).S);
	}
}
public class FontFile : Font
{
	readonly Letters face;
	public FontFile(byte[] b) { face = new Letters(b); }
	internal override Letters Face => face;
}
public class FontVariation : Font
{
	static readonly Dictionary<string, Letters> cuts = new Dictionary<string, Letters>();
	/// <summary>Folder with fixed weights of variable fonts, for example Cinzel-690.ttf.</summary>
	public static string Folder = "";
	public Var base_font, spacing_glyph = 0, spacing_space = 0;
	Var axes;
	Letters cut;
	public Var variation_opentype
	{
		get => axes;
		set
		{
			axes = value;
			foreach (var k in new Walk(value))
			{
				var name = Path.GetFileNameWithoutExtension(((Resource)base_font.O_).resource_path.Str) + "-" + value.Map.Get(k).I + ".ttf";
				if (!cuts.TryGetValue(name, out cut)) { var p = Path.Combine(Folder, name); cuts[name] = cut = File.Exists(p) ? new Letters(File.ReadAllBytes(p)) : null; }
			}
		}
	}
	internal override Letters Face => cut ?? ((Font)base_font.O_).Face;
	internal override float Extra => spacing_glyph.S;
}
public class TextServer : RefCounted
{
	public const long AUTOWRAP_OFF = 0, AUTOWRAP_ARBITRARY = 1, AUTOWRAP_WORD = 2, AUTOWRAP_WORD_SMART = 3, OVERRUN_NO_TRIMMING = 0, OVERRUN_TRIM_CHAR = 1, OVERRUN_TRIM_WORD = 2, OVERRUN_TRIM_ELLIPSIS = 3, OVERRUN_TRIM_WORD_ELLIPSIS = 4;
	public Var name_to_tag(Var n) => n;
}
public static class TextServerManager
{
	static readonly TextServer one = new TextServer();
	public static Var get_primary_interface() => one;
}
}
