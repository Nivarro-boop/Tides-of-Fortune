using System;
using System.Collections.Generic;
using System.Text;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Pieces and motions of the people, from assets/captain/figure.bin (tools/figure). Pieces are dyed and joined into one skinned surface.</summary>
public static class ArtFigure
{
	public const string PATH = "res://assets/captain/figure.bin";
	// Dye slots, as in tools/figure/sew.py.
	public const int FIXED = 0, SKIN = 1, HAIRY = 2, COAT = 3, ACCENT = 4, SHIRT = 5, TROUSERS = 6, LEATHER = 7, GOLD = 8, STEEL = 9, FELT = 10, LINING = 11, WOOD = 12, SLOTS = 13;

	public sealed class Piece { public int count, corners, at, info, index; }
	public sealed class Body { public readonly Dictionary<string, Piece[]> parts = new Dictionary<string, Piece[]>(); public F3[] at; public F4[] turn; }
	public sealed class Clip { public string name; public int frames, turn, move; public float end, pace, front; }

	public static string[] bones;
	public static int[] parents, moved;
	public static Body man, woman;
	public static readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
	static byte[] data;
	static int start;
	static short[] turns;
	static float rate;

	static float F(int at) => BitConverter.ToSingle(data, start + at);
	static string S(Var v) => v.Str;

	public static void Ready()
	{
		if (bones != null) return;
		data = Files.Bytes(PATH);
		int n = BitConverter.ToInt32(data, 8);
		start = 12 + n;
		Var head = JSON.parse_string(Encoding.UTF8.GetString(data, 12, n));
		Var list = head["bones"];
		int count = (int)list.size().I;
		var names = new string[count];
		parents = new int[count];
		for (int i = 0; i < count; i++) { names[i] = S(list[i][0]); parents[i] = (int)list[i][1].R; }
		moved = new int[(int)head["moved"].size().I];
		for (int i = 0; i < moved.Length; i++) moved[i] = (int)head["moved"][i].R;
		rate = (float)head["rate"].R;
		int end = 0;
		foreach (Var k in Iter(head["clips"]))
		{
			Var c = head["clips"][k];
			var o = new Clip { name = S(k), frames = (int)c["n"].R, end = (float)c["end"].R, pace = (float)c["pace"].R, turn = (int)c["turn"].R / 2, move = (int)c["move"].R };
			clips[o.name] = o;
			end = Math.Max(end, o.turn + o.frames * moved.Length * 4);
		}
		turns = new short[end];
		// Only the turns are numbers of two bytes; reading them once saves work in every picture.
		foreach (var c in clips.Values) Buffer.BlockCopy(data, start + c.turn * 2, turns, c.turn * 2, c.frames * moved.Length * 8);
		man = Read(head["sexes"]["Male"], count);
		woman = Read(head["sexes"]["Female"], count);
		bones = names;
		int left = Array.IndexOf(names, "Left leg"), right = Array.IndexOf(names, "Right leg");
		foreach (var c in clips.Values) c.front = Front(c, Array.IndexOf(moved, left), Array.IndexOf(moved, right));
	}

	static Body Read(Var v, int count)
	{
		var b = new Body { at = new F3[count], turn = new F4[count] };
		for (int i = 0; i < count; i++)
		{
			Var p = v["at"][i], t = v["turn"][i];
			b.at[i] = new F3((float)p[0].R, (float)p[1].R, (float)p[2].R);
			var m = new float[9];
			for (int k = 0; k < 9; k++) m[k] = (float)t[k].R;
			b.turn[i] = Q.Of(m);
		}
		foreach (Var k in Iter(v["parts"]))
		{
			Var l = v["parts"][k];
			var levels = new Piece[(int)l.size().I];
			for (int i = 0; i < levels.Length; i++) { Var q = l[i]; levels[i] = new Piece { count = (int)q["n"].R, corners = (int)q["m"].R, at = (int)q["corner"].R, info = (int)q["info"].R, index = (int)q["index"].R }; }
			b.parts[S(k)] = levels;
		}
		return b;
	}

	/// <summary>Moment of a gait (0..1) when the right leg is furthest ahead, so that walk, trot and sprint run in step.</summary>
	static float Front(Clip c, int left, int right)
	{
		double s = 0, k = 0;
		int n = Math.Max(1, c.frames - 1);
		for (int f = 0; f < n; f++)
		{
			double d = turns[c.turn + (f * moved.Length + right) * 4] - turns[c.turn + (f * moved.Length + left) * 4], a = 2 * Math.PI * f / n;
			s += d * Math.Sin(a); k += d * Math.Cos(a);
		}
		double at = Math.Atan2(s, k) / (2 * Math.PI);
		return (float)(at < 0 ? at + 1 : at);
	}

	/// <summary>Adds a share of one motion to the sums. low: share for hips and legs, high: for the rest.</summary>
	public static void Add(Clip c, float time, bool loop, float low, float high, F4[] sum, bool[] upper, ref F3 hips)
	{
		int last = c.frames - 1;
		float f = time * rate;
		if (loop) { f %= last; if (f < 0) f += last; } else f = Math.Clamp(f, 0, last);
		int a = Math.Min((int)f, last), b = Math.Min(a + 1, last), wide = moved.Length;
		f -= a;
		int p = c.turn + a * wide * 4, q = c.turn + b * wide * 4;
		for (int m = 0; m < wide; m++, p += 4, q += 4)
		{
			float w = upper[m] ? high : low;
			if (w <= 0) continue;
			w /= 32767f;
			float g = w * (1 - f), h = w * f;
			var t = new F4(turns[p] * g + turns[q] * h, turns[p + 1] * g + turns[q + 1] * h, turns[p + 2] * g + turns[q + 2] * h, turns[p + 3] * g + turns[q + 3] * h);
			var s = sum[m];
			float k = s.x * t.x + s.y * t.y + s.z * t.z + s.w * t.w < 0 ? -1 : 1;
			sum[m] = new F4(s.x + t.x * k, s.y + t.y * k, s.z + t.z * k, s.w + t.w * k);
		}
		int u = c.move + a * 12, v = c.move + b * 12;
		hips.x += low * (F(u) * (1 - f) + F(v) * f);
		hips.y += low * (F(u + 4) * (1 - f) + F(v + 4) * f);
		hips.z += low * (F(u + 8) * (1 - f) + F(v + 8) * f);
	}

	/// <summary>Joins pieces. dyes: colour of every slot as shown on screen.</summary>
	public static Var Join(Body body, List<string> names, F4[] dyes, int lod)
	{
		int corners = 0, points = 0;
		var list = new List<Piece>();
		foreach (var n in names)
		{
			if (!body.parts.TryGetValue(n, out var levels)) continue;
			if (lod >= levels.Length && lod > 0 && (n == "lids" || n == "ring" || n == "hilt")) continue;
			var p = levels[Math.Min(lod, levels.Length - 1)];
			list.Add(p); corners += p.count; points += p.corners;
		}
		var s = new Surface { count = corners, corners = points, points = new F3[corners], normals = new F3[corners], uv = new F2[corners], uv2 = new F2[corners], colors = new F4[corners], bones = new int[corners * 4], weights = new float[corners * 4], index = new int[points] };
		int c0 = 0, i0 = 0;
		foreach (var p in list)
		{
			int a = p.at, o = start + p.info;
			for (int i = 0; i < p.count; i++, a += 32, o += 12)
			{
				int c = c0 + i;
				s.points[c] = new F3(F(a), F(a + 4), F(a + 8));
				s.normals[c] = new F3(F(a + 12), F(a + 16), F(a + 20));
				s.uv[c] = new F2(F(a + 24), F(a + 28));
				int slot = data[o];
				var d = dyes[slot];
				s.colors[c] = new F4(d.x, d.y, d.z, data[o + 2] / 255f);
				s.uv2[c] = new F2(data[o + 1], slot);
				for (int k = 0; k < 4; k++) { s.bones[c * 4 + k] = data[o + 4 + k]; s.weights[c * 4 + k] = data[o + 8 + k] / 255f; }
			}
			for (int i = 0; i < p.corners; i++) s.index[i0 + i] = c0 + BitConverter.ToInt32(data, start + p.index + i * 4);
			c0 += p.count; i0 += p.corners;
		}
		var m = new ArrayMesh();
		m.Add(s);
		return m;
	}
}

/// <summary>Turns as four numbers, without detours over Var.</summary>
public static class Q
{
	public static readonly F4 ONE = new F4(0, 0, 0, 1);
	public static F4 Mul(F4 a, F4 b) => new F4(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x, a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
	public static F4 Back(F4 a) => new F4(-a.x, -a.y, -a.z, a.w);
	public static F3 Turn(F4 q, F3 v)
	{
		float tx = 2 * (q.y * v.z - q.z * v.y), ty = 2 * (q.z * v.x - q.x * v.z), tz = 2 * (q.x * v.y - q.y * v.x);
		return new F3(v.x + q.w * tx + q.y * tz - q.z * ty, v.y + q.w * ty + q.z * tx - q.x * tz, v.z + q.w * tz + q.x * ty - q.y * tx);
	}
	public static F4 Norm(F4 q) { float l = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); if (l < 1e-9f) return ONE; l = 1 / l; return new F4(q.x * l, q.y * l, q.z * l, q.w * l); }
	public static F4 Mix(F4 a, F4 b, float t)
	{
		float k = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -t : t, g = 1 - t;
		return Norm(new F4(a.x * g + b.x * k, a.y * g + b.y * k, a.z * g + b.z * k, a.w * g + b.w * k));
	}
	public static F4 X(float a) => new F4(MathF.Sin(a / 2), 0, 0, MathF.Cos(a / 2));
	public static F4 Y(float a) => new F4(0, MathF.Sin(a / 2), 0, MathF.Cos(a / 2));
	public static F4 Z(float a) => new F4(0, 0, MathF.Sin(a / 2), MathF.Cos(a / 2));
	/// <summary>Shortest turn from one direction to another.</summary>
	public static F4 Between(F3 a, F3 b)
	{
		a = Unit(a); b = Unit(b);
		float d = Dot(a, b);
		if (d < -.9999f) { var o = Unit(Cross(a, MathF.Abs(a.x) < .8f ? new F3(1, 0, 0) : new F3(0, 1, 0))); return new F4(o.x, o.y, o.z, 0); }
		var c = Cross(a, b);
		return Norm(new F4(c.x, c.y, c.z, 1 + d));
	}
	/// <summary>Turn of a frame given by rows (columns are the axes).</summary>
	public static F4 Of(float[] m)
	{
		float t = m[0] + m[4] + m[8];
		if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; return Norm(new F4((m[7] - m[5]) / s, (m[2] - m[6]) / s, (m[3] - m[1]) / s, s / 4)); }
		if (m[0] > m[4] && m[0] > m[8]) { float s = MathF.Sqrt(1 + m[0] - m[4] - m[8]) * 2; return Norm(new F4(s / 4, (m[1] + m[3]) / s, (m[2] + m[6]) / s, (m[7] - m[5]) / s)); }
		if (m[4] > m[8]) { float s = MathF.Sqrt(1 + m[4] - m[0] - m[8]) * 2; return Norm(new F4((m[1] + m[3]) / s, s / 4, (m[5] + m[7]) / s, (m[2] - m[6]) / s)); }
		{ float s = MathF.Sqrt(1 + m[8] - m[0] - m[4]) * 2; return Norm(new F4((m[2] + m[6]) / s, (m[5] + m[7]) / s, s / 4, (m[3] - m[1]) / s)); }
	}
	/// <summary>Turn that brings the pair of directions a, b to c, d.</summary>
	public static F4 Frame(F3 a, F3 b, F3 c, F3 d) => Mul(Basis(c, d), Back(Basis(a, b)));
	static F4 Basis(F3 a, F3 b)
	{
		a = Unit(a); var n = Unit(Cross(a, b)); b = Cross(n, a);
		return Of(new[] { a.x, b.x, n.x, a.y, b.y, n.y, a.z, b.z, n.z });
	}
	public static F3 Add(F3 a, F3 b) => new F3(a.x + b.x, a.y + b.y, a.z + b.z);
	public static F3 Sub(F3 a, F3 b) => new F3(a.x - b.x, a.y - b.y, a.z - b.z);
	public static F3 Mul(F3 a, float k) => new F3(a.x * k, a.y * k, a.z * k);
	public static F3 Mix(F3 a, F3 b, float t) => new F3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
	public static float Dot(F3 a, F3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
	public static F3 Cross(F3 a, F3 b) => new F3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
	public static float Len(F3 a) => MathF.Sqrt(Dot(a, a));
	public static F3 Unit(F3 a) { float l = Len(a); return l < 1e-9f ? new F3(0, 1, 0) : Mul(a, 1 / l); }
}
}
