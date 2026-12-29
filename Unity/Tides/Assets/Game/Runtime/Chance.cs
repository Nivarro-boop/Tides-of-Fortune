using System;

namespace TidesRuntime
{
/// <summary>PCG32 generator: the same seed gives the same world as before.</summary>
public sealed class Pcg
{
	const ulong INC = 1442695040888963407UL, SEED = 12047754176567800795UL;
	ulong state, inc, start, stream = INC;
	public Pcg() { Seed(SEED); }
	public Pcg(ulong s) { Seed(s); }
	public ulong State { get => state; set => state = value; }
	public ulong Start => start;
	public void Seed(ulong s)
	{
		start = s;
		state = 0;
		inc = stream << 1 | 1;
		Next();
		state += s;
		Next();
	}
	public uint Next()
	{
		ulong old = state;
		state = unchecked(old * 6364136223846793005UL + (inc | 1));
		uint x = (uint)((old >> 18 ^ old) >> 27);
		int rot = (int)(old >> 59);
		return x >> rot | x << (-rot & 31);
	}
	public uint Next(uint bound)
	{
		uint low = unchecked((uint)-(int)bound) % bound;
		for (; ; ) { uint r = Next(); if (r >= low) return r % bound; }
	}
	static int Zeros(uint v)
	{
		int n = 0;
		if ((v & 0xffff0000) == 0) { n += 16; v <<= 16; }
		if ((v & 0xff000000) == 0) { n += 8; v <<= 8; }
		if ((v & 0xf0000000) == 0) { n += 4; v <<= 4; }
		if ((v & 0xc0000000) == 0) { n += 2; v <<= 2; }
		return (v & 0x80000000) == 0 ? n + 1 : n;
	}
	public float Float()
	{
		uint e = Next();
		if (e == 0) return 0;
		return (float)((double)(float)(Next() | 0x80000001) * Math.Pow(2, -32 - Zeros(e)));
	}
	public double Double()
	{
		uint e = Next();
		if (e == 0) return 0;
		ulong m = (ulong)Next() << 32 | Next() | 0x8000000000000001UL;
		return (double)m * Math.Pow(2, -64 - Zeros(e));
	}
	public long Range(long a, long b)
	{
		if (a == b) return a;
		long lo = Math.Min(a, b), hi = Math.Max(a, b);
		uint d = (uint)(hi - lo);
		return d == uint.MaxValue ? lo + Next() : lo + Next(d + 1);
	}
}

public sealed class RandomNumberGenerator : RefCounted
{
	static ulong mix = (ulong)DateTime.Now.Ticks;
	readonly Pcg p = new Pcg(unchecked(mix += 0x9E3779B97F4A7C15UL));
	public Var seed { get => (long)p.Start; set => p.Seed((ulong)value.I); }
	public Var state { get => (long)p.State; set => p.State = (ulong)value.I; }
	public Var randomize() { p.Seed(unchecked(mix += 0x9E3779B97F4A7C15UL)); return default; }
	public Var randi() => (long)p.Next();
	public Var randf() => p.Float();
	public Var randf_range(Var a, Var b) { float x = (float)a.R, y = (float)b.R; return (float)((float)(p.Float() * (float)(y - x)) + x); }
	public Var randi_range(Var a, Var b) => p.Range((int)a.I, (int)b.I);
}

/// <summary>Hash values with the arithmetic of the original engine: world layouts depend on them.</summary>
public static class Hash
{
	static uint Rot(uint x, int r) => x << r | x >> 32 - r;
	static uint One(uint k, uint h = 0x7F07C65)
	{
		unchecked
		{
			k *= 0xcc9e2d51; k = Rot(k, 15); k *= 0x1b873593;
			h ^= k; h = Rot(h, 13);
			return h * 5 + 0xe6546b64;
		}
	}
	static uint One64(ulong k, uint h = 0x7F07C65) => One((uint)(k >> 32), One((uint)k, h));
	static uint Single(float f, uint h = 0x7F07C65)
	{
		uint b = f == 0 ? 0 : float.IsNaN(f) ? 0x7fc00000 : BitConverter.ToUInt32(BitConverter.GetBytes(f), 0);
		return One(b, h);
	}
	static uint Double(double d, uint h = 0x7F07C65)
	{
		ulong b = d == 0 ? 0 : double.IsNaN(d) ? 0x7ff8000000000000UL : (ulong)BitConverter.DoubleToInt64Bits(d);
		return One64(b, h);
	}
	static uint Fmix(uint h) { unchecked { h ^= h >> 16; h *= 0x85ebca6b; h ^= h >> 13; h *= 0xc2b2ae35; return h ^ h >> 16; } }
	static uint Wang(ulong v)
	{
		unchecked
		{
			v = ~v + (v << 18); v ^= v >> 31; v *= 21; v ^= v >> 11; v += v << 6; v ^= v >> 22;
			return (uint)v;
		}
	}
	public static uint Of(string s)
	{
		uint h = 5381;
		unchecked
		{
			for (int i = 0; i < s.Length; i++)
			{
				h = (h << 5) + h + (uint)Letters.Code(s, ref i);
			}
		}
		return h;
	}
	public static uint Of(in Var v, int depth)
	{
		if (depth > 32) return 0;
		switch (v.K_)
		{
			case Var.NIL: return 0;
			case Var.BOOL: return v.N_ != 0 ? 1u : 0u;
			case Var.INT: return Wang((ulong)v.N_);
			case Var.FLOAT: return Double(v.D_);
			case Var.STRING: return Of((string)v.O_);
			case Var.VEC2: return Fmix(Single(v.Y_, Single(v.X_)));
			case Var.VEC2I: return Fmix(One((uint)(int)v.Y_, One((uint)(int)v.X_)));
			case Var.VEC3: return Fmix(Single(v.Z_, Single(v.Y_, Single(v.X_))));
			case Var.COLOR: case Var.VEC4: return Fmix(Single(v.W_, Single(v.Z_, Single(v.Y_, Single(v.X_)))));
			case Var.DICT:
			{
				uint h = One(Var.DICT);
				var d = v.Map;
				for (int i = d.Next(0); i >= 0; i = d.Next(i + 1)) { h = One(Of(d.KeyAt(i), depth + 1), h); h = One(Of(d.ValueAt(i), depth + 1), h); }
				return Fmix(h);
			}
			case Var.OBJECT: return Wang((ulong)((Obj)v.O_).Id);
		}
		if (v.O_ is Seq s)
		{
			uint h = One((uint)v.K_);
			for (int i = 0; i < s.Count; i++) h = One(Of(s.At(i), depth + 1), h);
			return Fmix(h);
		}
		return (uint)Dict.HashOf(v);
	}
}

/// <summary>Simplex noise with layered octaves, as used for the shape of the archipelago.</summary>
public sealed class FastNoiseLite : Resource
{
	public Var noise_type = 1, seed = 0, frequency = .01, fractal_type = 1, fractal_octaves = 5, fractal_lacunarity = 2.0, fractal_gain = .5, fractal_weighted_strength = 0.0;
	public Var offset = Var.V3(0, 0, 0);
	const int PX = 501125321, PY = 1136930381;
	static readonly float[] grad = Gradients();
	static float[] Gradients()
	{
		float[] g24 = {
			0.130526192220052f, 0.99144486137381f, 0.38268343236509f, 0.923879532511287f, 0.608761429008721f, 0.793353340291235f, 0.793353340291235f, 0.608761429008721f,
			0.923879532511287f, 0.38268343236509f, 0.99144486137381f, 0.130526192220051f, 0.99144486137381f, -0.130526192220051f, 0.923879532511287f, -0.38268343236509f,
			0.793353340291235f, -0.60876142900872f, 0.608761429008721f, -0.793353340291235f, 0.38268343236509f, -0.923879532511287f, 0.130526192220052f, -0.99144486137381f,
			-0.130526192220052f, -0.99144486137381f, -0.38268343236509f, -0.923879532511287f, -0.608761429008721f, -0.793353340291235f, -0.793353340291235f, -0.608761429008721f,
			-0.923879532511287f, -0.38268343236509f, -0.99144486137381f, -0.130526192220052f, -0.99144486137381f, 0.130526192220051f, -0.923879532511287f, 0.38268343236509f,
			-0.793353340291235f, 0.608761429008721f, -0.608761429008721f, 0.793353340291235f, -0.38268343236509f, 0.923879532511287f, -0.130526192220052f, 0.99144486137381f };
		float[] g8 = { 0.38268343236509f, 0.923879532511287f, 0.923879532511287f, 0.38268343236509f, 0.923879532511287f, -0.38268343236509f, 0.38268343236509f, -0.923879532511287f,
			-0.38268343236509f, -0.923879532511287f, -0.923879532511287f, -0.38268343236509f, -0.923879532511287f, 0.38268343236509f, -0.38268343236509f, 0.923879532511287f };
		var r = new float[256];
		for (int i = 0; i < 240; i++) r[i] = g24[i % 48];
		for (int i = 0; i < 16; i++) r[240 + i] = g8[i];
		return r;
	}
	static float Grad(int seed, int x, int y, float dx, float dy)
	{
		int h = unchecked((seed ^ x ^ y) * 0x27d4eb2d);
		h ^= h >> 15;
		h &= 127 << 1;
		return dx * grad[h] + dy * grad[h | 1];
	}
	static float Simplex(int seed, float x, float y)
	{
		const float SQRT3 = 1.7320508075688772935274463415059f, G2 = (3 - SQRT3) / 6;
		int i = x >= 0 ? (int)x : (int)x - 1, j = y >= 0 ? (int)y : (int)y - 1;
		float xi = x - i, yi = y - j, t = (xi + yi) * G2, x0 = xi - t, y0 = yi - t;
		unchecked { i *= PX; j *= PY; }
		float n0, n1, n2, a = 0.5f - x0 * x0 - y0 * y0;
		n0 = a <= 0 ? 0 : a * a * (a * a) * Grad(seed, i, j, x0, y0);
		float c = 2 * (1 - 2 * G2) * (1 / G2 - 2) * t + (-2 * (1 - 2 * G2) * (1 - 2 * G2) + a);
		if (c <= 0) n2 = 0;
		else { float x2 = x0 + (2 * G2 - 1), y2 = y0 + (2 * G2 - 1); n2 = c * c * (c * c) * Grad(seed, unchecked(i + PX), unchecked(j + PY), x2, y2); }
		if (y0 > x0)
		{
			float x1 = x0 + G2, y1 = y0 + (G2 - 1), b = 0.5f - x1 * x1 - y1 * y1;
			n1 = b <= 0 ? 0 : b * b * (b * b) * Grad(seed, i, unchecked(j + PY), x1, y1);
		}
		else
		{
			float x1 = x0 + (G2 - 1), y1 = y0 + G2, b = 0.5f - x1 * x1 - y1 * y1;
			n1 = b <= 0 ? 0 : b * b * (b * b) * Grad(seed, unchecked(i + PX), j, x1, y1);
		}
		return (n0 + n1 + n2) * 99.83685446303647f;
	}
	/// <summary>Smooth simplex noise (OpenSimplex2S), the engine's default kind.</summary>
	static float SmoothSimplex(int seed, float x, float y)
	{
		const float SQRT3 = 1.7320508075688772935274463415059f, G2 = (3 - SQRT3) / 6;
		int i = x >= 0 ? (int)x : (int)x - 1, j = y >= 0 ? (int)y : (int)y - 1;
		float xi = x - i, yi = y - j;
		unchecked { i *= PX; j *= PY; }
		int i1 = unchecked(i + PX), j1 = unchecked(j + PY);
		float t = (xi + yi) * G2, x0 = xi - t, y0 = yi - t;
		float a0 = (2.0f / 3.0f) - x0 * x0 - y0 * y0;
		float value = a0 * a0 * (a0 * a0) * Grad(seed, i, j, x0, y0);
		float a1 = 2 * (1 - 2 * G2) * (1 / G2 - 2) * t + (-2 * (1 - 2 * G2) * (1 - 2 * G2) + a0);
		float x1 = x0 - (1 - 2 * G2), y1 = y0 - (1 - 2 * G2);
		value += a1 * a1 * (a1 * a1) * Grad(seed, i1, j1, x1, y1);
		float xmyi = xi - yi;
		if (t > G2)
		{
			if (xi + xmyi > 1)
			{
				float x2 = x0 + (3 * G2 - 2), y2 = y0 + (3 * G2 - 1), a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, unchecked(i + (PX << 1)), unchecked(j + PY), x2, y2);
			}
			else
			{
				float x2 = x0 + G2, y2 = y0 + (G2 - 1), a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, i, unchecked(j + PY), x2, y2);
			}
			if (yi - xmyi > 1)
			{
				float x3 = x0 + (3 * G2 - 1), y3 = y0 + (3 * G2 - 2), a3 = (2.0f / 3.0f) - x3 * x3 - y3 * y3;
				if (a3 > 0) value += a3 * a3 * (a3 * a3) * Grad(seed, unchecked(i + PX), unchecked(j + (PY << 1)), x3, y3);
			}
			else
			{
				float x3 = x0 + (G2 - 1), y3 = y0 + G2, a3 = (2.0f / 3.0f) - x3 * x3 - y3 * y3;
				if (a3 > 0) value += a3 * a3 * (a3 * a3) * Grad(seed, unchecked(i + PX), j, x3, y3);
			}
		}
		else
		{
			if (xi + xmyi < 0)
			{
				float x2 = x0 + (1 - G2), y2 = y0 - G2, a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, unchecked(i - PX), j, x2, y2);
			}
			else
			{
				float x2 = x0 + (G2 - 1), y2 = y0 + G2, a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, unchecked(i + PX), j, x2, y2);
			}
			if (yi < xmyi)
			{
				float x2 = x0 - G2, y2 = y0 - (G2 - 1), a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, i, unchecked(j - PY), x2, y2);
			}
			else
			{
				float x2 = x0 + G2, y2 = y0 + (G2 - 1), a2 = (2.0f / 3.0f) - x2 * x2 - y2 * y2;
				if (a2 > 0) value += a2 * a2 * (a2 * a2) * Grad(seed, i, unchecked(j + PY), x2, y2);
			}
		}
		return value * 18.24196194486065f;
	}
	public Var get_noise_2dv(Var p) => get_noise_2d(p.X_, p.Y_);
	public Var get_noise_2d(Var px, Var py)
	{
		float f = (float)frequency.R, x = ((float)px.R + offset.X_) * f, y = ((float)py.R + offset.Y_) * f;
		const float F2 = 0.5f * (1.7320508075688772935274463415059f - 1);
		float t = (x + y) * F2;
		x += t; y += t;
		int s = (int)seed.I, n = (int)fractal_octaves.I;
		bool smooth = noise_type.I == 1;
		if (fractal_type.I == 0) return smooth ? SmoothSimplex(s, x, y) : Simplex(s, x, y);
		float gain = (float)fractal_gain.R, amp = gain, total = 1;
		for (int i = 1; i < n; i++) { total += amp; amp *= gain; }
		amp = 1 / total;
		float sum = 0, lac = (float)fractal_lacunarity.R;
		for (int i = 0; i < n; i++)
		{
			float v = smooth ? SmoothSimplex(unchecked(s++), x, y) : Simplex(unchecked(s++), x, y);
			sum += v * amp;
			x *= lac; y *= lac;
			amp *= gain;
		}
		return sum;
	}
}
}
