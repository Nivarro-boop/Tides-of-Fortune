using System;

namespace TidesRuntime
{
/// <summary>Components of vectors, colours, rectangles and transforms.</summary>
public static class Parts
{
	public static Var At(in Var v, int i)
	{
		switch (v.K_)
		{
			case Var.VEC2: if (i < 2) return i == 0 ? v.X_ : v.Y_; break;
			case Var.VEC2I: if (i < 2) return (long)(i == 0 ? v.X_ : v.Y_); break;
			case Var.VEC3: if (i < 3) return i == 0 ? v.X_ : i == 1 ? v.Y_ : v.Z_; break;
			case Var.VEC3I: if (i < 3) return (long)(i == 0 ? v.X_ : i == 1 ? v.Y_ : v.Z_); break;
			case Var.COLOR: case Var.VEC4: case Var.QUAT: return i == 0 ? v.X_ : i == 1 ? v.Y_ : i == 2 ? v.Z_ : v.W_;
			case Var.BASIS: if (i < 3) { var c = Mats.Column(v.M, i); return Var.V3(c.x, c.y, c.z); } break;
		}
		G.Fault("No component " + "xyzw"[i & 3] + " on " + G.TypeName(v.K_));
		return default;
	}
	public static void Put(ref Var v, int i, in Var w)
	{
		if (v.K_ == Var.BASIS)
		{
			var m = (float[])v.M.Clone();
			m[i] = w.X_; m[3 + i] = w.Y_; m[6 + i] = w.Z_;
			v.O_ = m;
			return;
		}
		if (v.O_ != null || v.K_ < Var.VEC2) { G.Fault("Cannot set component " + "xyzw"[i & 3] + " on " + G.TypeName(v.K_)); return; }
		float f = v.K_ == Var.VEC2I || v.K_ == Var.VEC3I ? w.I : (float)w.R;
		if (i == 0) v.X_ = f; else if (i == 1) v.Y_ = f; else if (i == 2) v.Z_ = f; else v.W_ = f;
	}

	public static Var Get(in Var v, Key k)
	{
		switch (k.s)
		{
			case "x": return At(v, 0);
			case "y": return At(v, 1);
			case "z": return At(v, 2);
			case "w": return At(v, 3);
			case "r": return At(v, 0);
			case "g": return At(v, 1);
			case "b": return At(v, 2);
			case "a": return At(v, 3);
			case "position":
				if (v.K_ == Var.RECT2) return Var.V2(v.X_, v.Y_);
				if (v.K_ == Var.RECT2I) return Var.V2i((long)v.X_, (long)v.Y_);
				if (v.K_ == Var.AABB) return Var.V3(v.M[0], v.M[1], v.M[2]);
				break;
			case "size":
				if (v.K_ == Var.RECT2) return Var.V2(v.Z_, v.W_);
				if (v.K_ == Var.RECT2I) return Var.V2i((long)v.Z_, (long)v.W_);
				if (v.K_ == Var.AABB) return Var.V3(v.M[3], v.M[4], v.M[5]);
				break;
			case "end":
				if (v.K_ == Var.RECT2) return Var.V2(v.X_ + v.Z_, v.Y_ + v.W_);
				if (v.K_ == Var.RECT2I) return Var.V2i((long)(v.X_ + v.Z_), (long)(v.Y_ + v.W_));
				if (v.K_ == Var.AABB) return Var.V3(v.M[0] + v.M[3], v.M[1] + v.M[4], v.M[2] + v.M[5]);
				break;
			case "origin":
				if (v.K_ == Var.XFORM) return Var.V3(v.M[9], v.M[10], v.M[11]);
				break;
			case "basis":
				if (v.K_ == Var.XFORM) return Mats.BasisOf(v);
				break;
			case "h": return Color.Hsv(v).x;
			case "s": return Color.Hsv(v).y;
			case "v": return Color.Hsv(v).z;
		}
		G.Fault("No '" + k.s + "' on " + G.TypeName(v.K_));
		return default;
	}

	public static void Set(ref Var v, Key k, in Var w)
	{
		switch (k.s)
		{
			case "x": case "r": Put(ref v, 0, w); return;
			case "y": case "g": Put(ref v, 1, w); return;
			case "z": case "b": Put(ref v, 2, w); return;
			case "w": case "a": Put(ref v, 3, w); return;
			case "position":
				if (v.K_ == Var.RECT2) { v.X_ = w.X_; v.Y_ = w.Y_; return; }
				if (v.K_ == Var.AABB) { v.O_ = new[] { w.X_, w.Y_, w.Z_, v.M[3], v.M[4], v.M[5] }; return; }
				break;
			case "size":
				if (v.K_ == Var.RECT2) { v.Z_ = w.X_; v.W_ = w.Y_; return; }
				if (v.K_ == Var.AABB) { v.O_ = new[] { v.M[0], v.M[1], v.M[2], w.X_, w.Y_, w.Z_ }; return; }
				break;
			case "end":
				if (v.K_ == Var.RECT2) { v.Z_ = w.X_ - v.X_; v.W_ = w.Y_ - v.Y_; return; }
				break;
			case "origin":
				if (v.K_ == Var.XFORM) { v = Mats.Place(Mats.BasisOf(v), w.P3); return; }
				break;
			case "basis":
				if (v.K_ == Var.XFORM) { v = Mats.Place(w, Mats.Origin(v)); return; }
				break;
			case "h": case "s": case "v":
			{
				var c = Color.Hsv(v);
				float f = (float)w.R;
				v = Color.FromHsv(k.s == "h" ? f : c.x, k.s == "s" ? f : c.y, k.s == "v" ? f : c.z, v.W_);
				return;
			}
		}
		G.Fault("Cannot set '" + k.s + "' on " + G.TypeName(v.K_));
	}
}

public static class Vector2
{
	public static readonly Var ZERO = Var.V2(0, 0), ONE = Var.V2(1, 1), UP = Var.V2(0, -1), DOWN = Var.V2(0, 1), LEFT = Var.V2(-1, 0), RIGHT = Var.V2(1, 0), INF = Var.V2(float.PositiveInfinity, float.PositiveInfinity);
	public static Var from_angle(Var a) => Var.V2(MathF.Cos((float)a.R), MathF.Sin((float)a.R));
}
public static class Vector2i
{
	public static readonly Var ZERO = Var.V2i(0, 0), ONE = Var.V2i(1, 1), UP = Var.V2i(0, -1), DOWN = Var.V2i(0, 1), LEFT = Var.V2i(-1, 0), RIGHT = Var.V2i(1, 0);
}
public static class Vector3
{
	public static readonly Var ZERO = Var.V3(0, 0, 0), ONE = Var.V3(1, 1, 1), UP = Var.V3(0, 1, 0), DOWN = Var.V3(0, -1, 0), LEFT = Var.V3(-1, 0, 0), RIGHT = Var.V3(1, 0, 0), FORWARD = Var.V3(0, 0, -1), BACK = Var.V3(0, 0, 1),
		INF = Var.V3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
}
public static class Quaternion
{
	public static readonly Var IDENTITY = Var.F(Var.QUAT, 0, 0, 0, 1);
	public static Var from_euler(Var e) => Mats.ToQuat(Mats.FromEuler(e.P3));
}
public static class Basis
{
	public static readonly Var IDENTITY = Mats.Identity();
	public static Var from_euler(Var e) => Mats.FromEuler(e.P3);
	public static Var from_scale(Var s) => Mats.Rows(s.X_, 0, 0, 0, s.Y_, 0, 0, 0, s.Z_);
	public static Var looking_at(Var d) => Mats.Look(d.P3, new F3(0, 1, 0), false);
	public static Var looking_at(Var d, Var up) => Mats.Look(d.P3, up.P3, false);
	public static Var looking_at(Var d, Var up, Var front) => Mats.Look(d.P3, up.P3, front.Ok);
}
public static class Transform3D
{
	public static readonly Var IDENTITY = Mats.Place(Mats.Identity(), default);
}

public static class String
{
	public static Var chr(Var n) => char.ConvertFromUtf32((int)n.I);
}

public static class Color
{
	public static readonly Var WHITE = Var.Col(1, 1, 1), BLACK = Var.Col(0, 0, 0), TRANSPARENT = Var.Col(1, 1, 1, 0), RED = Var.Col(1, 0, 0), GREEN = Var.Col(0, 1, 0), BLUE = Var.Col(0, 0, 1),
		YELLOW = Var.Col(1, 1, 0), ORANGE = Var.Col(1, 165 / 255f, 0), GRAY = Var.Col(190 / 255f, 190 / 255f, 190 / 255f), GOLD = Var.Col(1, 215 / 255f, 0), MAGENTA = Var.Col(1, 0, 1), CYAN = Var.Col(0, 1, 1);

	public static Var Parse(string s)
	{
		if (s.StartsWith("#")) s = s.Substring(1);
		bool hex = s.Length == 3 || s.Length == 4 || s.Length == 6 || s.Length == 8;
		foreach (char c in s) hex &= Uri.IsHexDigit(c);
		if (hex)
		{
			if (s.Length < 5) { var t = ""; foreach (char c in s) t += new string(c, 2); s = t; }
			float P(int i) => Convert.ToInt32(s.Substring(i, 2), 16) / 255f;
			return Var.Col(P(0), P(2), P(4), s.Length == 8 ? P(6) : 1);
		}
		var f = typeof(Color).GetField(s.ToUpperInvariant());
		if (f != null) return (Var)f.GetValue(null);
		G.Fault("Unknown colour " + s);
		return default;
	}
	public static Var html(Var s) => Parse(s.Str);
	public static Var from_hsv(Var h, Var s, Var v) => FromHsv((float)h.R, (float)s.R, (float)v.R, 1);
	public static Var from_hsv(Var h, Var s, Var v, Var a) => FromHsv((float)h.R, (float)s.R, (float)v.R, (float)a.R);
	public static Var FromHsv(float h, float s, float v, float a)
	{
		if (s == 0) return Var.Col(v, v, v, a);
		h *= 6;
		h %= 6;
		int i = (int)MathF.Floor(h);
		float f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
		switch (i)
		{
			case 0: return Var.Col(v, t, p, a);
			case 1: return Var.Col(q, v, p, a);
			case 2: return Var.Col(p, v, t, a);
			case 3: return Var.Col(p, q, v, a);
			case 4: return Var.Col(t, p, v, a);
		}
		return Var.Col(v, p, q, a);
	}
	public static F3 Hsv(in Var c)
	{
		float lo = Math.Min(c.X_, Math.Min(c.Y_, c.Z_)), hi = Math.Max(c.X_, Math.Max(c.Y_, c.Z_)), d = hi - lo, h = 0;
		if (d != 0)
		{
			h = c.X_ == hi ? (c.Y_ - c.Z_) / d : c.Y_ == hi ? 2 + (c.Z_ - c.X_) / d : 4 + (c.X_ - c.Y_) / d;
			h /= 6;
			if (h < 0) h += 1;
		}
		return new F3(h, hi != 0 ? d / hi : 0, hi);
	}
	public static float ToLinear(float v) => v < 0.04045f ? v * (1 / 12.92f) : MathF.Pow((v + 0.055f) * (1 / 1.055f), 2.4f);
	public static float ToSrgb(float v) => v < 0.0031308f ? 12.92f * v : 1.055f * MathF.Pow(v, 1 / 2.4f) - 0.055f;
}
}
