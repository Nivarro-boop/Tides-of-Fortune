using System;

namespace TidesRuntime
{
/// <summary>Rotation matrices (9 floats, rows), transforms (12 floats: matrix and origin) and quaternions.</summary>
public static class Mats
{
	public static Var Identity() => Var.Box(Var.BASIS, new float[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 });
	public static Var Rows(float a, float b, float c, float d, float e, float f, float g, float h, float i) => Var.Box(Var.BASIS, new[] { a, b, c, d, e, f, g, h, i });
	public static Var Columns(F3 x, F3 y, F3 z) => Rows(x.x, y.x, z.x, x.y, y.y, z.y, x.z, y.z, z.z);
	public static F3 Column(float[] m, int c) => new F3(m[c], m[3 + c], m[6 + c]);
	public static Var Place(in Var b, F3 o)
	{
		var m = new float[12];
		Array.Copy(b.M, m, 9);
		m[9] = o.x; m[10] = o.y; m[11] = o.z;
		return Var.Box(Var.XFORM, m);
	}
	public static Var BasisOf(in Var t)
	{
		if (t.K_ == Var.BASIS) return t;
		var m = new float[9];
		Array.Copy(t.M, m, 9);
		return Var.Box(Var.BASIS, m);
	}
	public static F3 Origin(in Var t) => t.M.Length > 9 ? new F3(t.M[9], t.M[10], t.M[11]) : default;
	public static F3 Turn(float[] m, F3 v) => new F3(m[0] * v.x + m[1] * v.y + m[2] * v.z, m[3] * v.x + m[4] * v.y + m[5] * v.z, m[6] * v.x + m[7] * v.y + m[8] * v.z);
	public static F3 Apply(float[] m, F3 v) { var r = Turn(m, v); return m.Length > 9 ? new F3(r.x + m[9], r.y + m[10], r.z + m[11]) : r; }
	static float[] Mul3(float[] a, float[] b)
	{
		var r = new float[9];
		for (int i = 0; i < 3; i++)
			for (int j = 0; j < 3; j++) r[i * 3 + j] = a[i * 3] * b[j] + a[i * 3 + 1] * b[3 + j] + a[i * 3 + 2] * b[6 + j];
		return r;
	}
	static Var V(F3 v) => Var.V3(v.x, v.y, v.z);

	public static Var Mul(in Var a, in Var b)
	{
		if (a.K_ == Var.QUAT)
		{
			if (b.K_ == Var.QUAT)
				return Var.F(Var.QUAT, a.W_ * b.X_ + a.X_ * b.W_ + a.Y_ * b.Z_ - a.Z_ * b.Y_, a.W_ * b.Y_ + a.Y_ * b.W_ + a.Z_ * b.X_ - a.X_ * b.Z_,
					a.W_ * b.Z_ + a.Z_ * b.W_ + a.X_ * b.Y_ - a.Y_ * b.X_, a.W_ * b.W_ - a.X_ * b.X_ - a.Y_ * b.Y_ - a.Z_ * b.Z_);
			if (b.K_ == Var.VEC3) return V(Turn(a, b.P3));
		}
		else if (a.K_ == Var.BASIS || a.K_ == Var.XFORM)
		{
			var m = a.M;
			if (b.K_ == Var.VEC3) return V(Apply(m, b.P3));
			if (b.K_ == Var.BASIS || b.K_ == Var.XFORM)
			{
				var r = Var.Box(Var.BASIS, Mul3(m, b.M));
				return a.K_ == Var.BASIS && b.K_ == Var.BASIS ? r : Place(r, Apply(m, Origin(b)));
			}
			if (b.O_ is List3 l)
			{
				var r = new List3();
				r.Resize(l.Count);
				for (int i = 0; i < l.Count; i++) r.a[i] = Apply(m, l.a[i]);
				return r;
			}
			if (b.K_ == Var.AABB)
			{
				var q = b.M;
				F3 lo = Apply(m, new F3(q[0], q[1], q[2])), hi = lo;
				for (int i = 1; i < 8; i++)
				{
					var p = Apply(m, new F3(q[0] + ((i & 1) != 0 ? q[3] : 0), q[1] + ((i & 2) != 0 ? q[4] : 0), q[2] + ((i & 4) != 0 ? q[5] : 0)));
					lo = new F3(Math.Min(lo.x, p.x), Math.Min(lo.y, p.y), Math.Min(lo.z, p.z));
					hi = new F3(Math.Max(hi.x, p.x), Math.Max(hi.y, p.y), Math.Max(hi.z, p.z));
				}
				return Var.Box(Var.AABB, new[] { lo.x, lo.y, lo.z, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z });
			}
		}
		else if (a.K_ == Var.VEC3 && (b.K_ == Var.BASIS || b.K_ == Var.XFORM))
		{
			var m = b.M;
			F3 v = a.P3, o = Origin(b);
			v = new F3(v.x - o.x, v.y - o.y, v.z - o.z);
			return Var.V3(m[0] * v.x + m[3] * v.y + m[6] * v.z, m[1] * v.x + m[4] * v.y + m[7] * v.z, m[2] * v.x + m[5] * v.y + m[8] * v.z);
		}
		G.Fault("Invalid operands " + G.TypeName(a.K_) + " * " + G.TypeName(b.K_));
		return default;
	}

	public static F3 Turn(in Var q, F3 v)
	{
		F3 u = new F3(q.X_, q.Y_, q.Z_), c = Cross(u, v), d = Cross(u, c);
		return new F3(v.x + (c.x * q.W_ + d.x) * 2, v.y + (c.y * q.W_ + d.y) * 2, v.z + (c.z * q.W_ + d.z) * 2);
	}
	public static F3 Cross(F3 a, F3 b) => new F3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
	public static float Dot(F3 a, F3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
	public static F3 Norm(F3 v) { float l = v.x * v.x + v.y * v.y + v.z * v.z; if (l == 0) return default; l = MathF.Sqrt(l); return new F3(v.x / l, v.y / l, v.z / l); }

	public static Var FromAxis(F3 a, float angle)
	{
		float d = MathF.Sqrt(Dot(a, a));
		if (d == 0) return Var.F(Var.QUAT, 0, 0, 0, 0);
		float s = MathF.Sin(angle * 0.5f) / d;
		return Var.F(Var.QUAT, a.x * s, a.y * s, a.z * s, MathF.Cos(angle * 0.5f));
	}
	public static Var FromArc(F3 a, F3 b)
	{
		F3 n = Norm(a), m = Norm(b), c = Cross(n, m);
		float d = Dot(n, m);
		if (d < -1 + 1e-6f)
		{
			var axis = Math.Abs(n.x) <= Math.Abs(n.y) && Math.Abs(n.x) <= Math.Abs(n.z) ? new F3(1, 0, 0) : new F3(0, 1, 0);
			var p = Norm(Cross(n, axis));
			return Var.F(Var.QUAT, p.x, p.y, p.z, 0);
		}
		float s = MathF.Sqrt((1 + d) * 2), rs = 1 / s;
		return NormQuat(Var.F(Var.QUAT, c.x * rs, c.y * rs, c.z * rs, s * 0.5f));
	}
	public static Var FromQuat(in Var q)
	{
		float d = q.X_ * q.X_ + q.Y_ * q.Y_ + q.Z_ * q.Z_ + q.W_ * q.W_, s = 2 / d, xs = q.X_ * s, ys = q.Y_ * s, zs = q.Z_ * s, wx = q.W_ * xs, wy = q.W_ * ys, wz = q.W_ * zs,
			xx = q.X_ * xs, xy = q.X_ * ys, xz = q.X_ * zs, yy = q.Y_ * ys, yz = q.Y_ * zs, zz = q.Z_ * zs;
		return Rows(1 - (yy + zz), xy - wz, xz + wy, xy + wz, 1 - (xx + zz), yz - wx, xz - wy, yz + wx, 1 - (xx + yy));
	}
	public static Var NormQuat(in Var q)
	{
		float l = MathF.Sqrt(q.X_ * q.X_ + q.Y_ * q.Y_ + q.Z_ * q.Z_ + q.W_ * q.W_);
		return l == 0 ? q : Var.F(Var.QUAT, q.X_ / l, q.Y_ / l, q.Z_ / l, q.W_ / l);
	}
	/// <summary>Rotation of a matrix, scale removed.</summary>
	public static Var ToQuat(in Var b)
	{
		var m = Ortho(b).M;
		if (Det(m) < 0) { m = (float[])m.Clone(); for (int i = 0; i < 9; i++) m[i] = -m[i]; }
		float t = m[0] + m[4] + m[8];
		var q = new float[4];
		if (t > 0)
		{
			float s = MathF.Sqrt(t + 1);
			q[3] = s * 0.5f;
			s = 0.5f / s;
			q[0] = (m[7] - m[5]) * s; q[1] = (m[2] - m[6]) * s; q[2] = (m[3] - m[1]) * s;
		}
		else
		{
			int i = m[0] < m[4] ? m[4] < m[8] ? 2 : 1 : m[0] < m[8] ? 2 : 0, j = (i + 1) % 3, k = (i + 2) % 3;
			float s = MathF.Sqrt(m[i * 3 + i] - m[j * 3 + j] - m[k * 3 + k] + 1);
			q[i] = s * 0.5f;
			s = 0.5f / s;
			q[3] = (m[k * 3 + j] - m[j * 3 + k]) * s;
			q[j] = (m[j * 3 + i] + m[i * 3 + j]) * s;
			q[k] = (m[k * 3 + i] + m[i * 3 + k]) * s;
		}
		return Var.F(Var.QUAT, q[0], q[1], q[2], q[3]);
	}
	public static Var Slerp(in Var a, in Var b, float t)
	{
		float c = a.X_ * b.X_ + a.Y_ * b.Y_ + a.Z_ * b.Z_ + a.W_ * b.W_, s = 1;
		if (c < 0) { c = -c; s = -1; }
		float u, v;
		if (1 - c > 0.00001f)
		{
			float o = MathF.Acos(c), n = MathF.Sin(o);
			u = MathF.Sin((1 - t) * o) / n;
			v = MathF.Sin(t * o) / n;
		}
		else { u = 1 - t; v = t; }
		v *= s;
		return Var.F(Var.QUAT, u * a.X_ + v * b.X_, u * a.Y_ + v * b.Y_, u * a.Z_ + v * b.Z_, u * a.W_ + v * b.W_);
	}

	public static Var FromEuler(F3 e)
	{
		float c = MathF.Cos(e.x), s = MathF.Sin(e.x);
		float[] x = { 1, 0, 0, 0, c, -s, 0, s, c };
		c = MathF.Cos(e.y); s = MathF.Sin(e.y);
		float[] y = { c, 0, s, 0, 1, 0, -s, 0, c };
		c = MathF.Cos(e.z); s = MathF.Sin(e.z);
		float[] z = { c, -s, 0, s, c, 0, 0, 0, 1 };
		return Var.Box(Var.BASIS, Mul3(Mul3(y, x), z));
	}
	public static Var Euler(in Var b)
	{
		var m = b.M;
		float v = m[5];
		if (v < 1 - 0.00001f)
		{
			if (v > -(1 - 0.00001f))
			{
				if (m[3] == 0 && m[1] == 0 && m[2] == 0 && m[6] == 0 && m[0] == 1) return Var.V3(MathF.Atan2(-v, m[4]), 0, 0);
				return Var.V3(MathF.Asin(-v), MathF.Atan2(m[2], m[8]), MathF.Atan2(m[3], m[4]));
			}
			return Var.V3(MathF.PI / 2, MathF.Atan2(m[1], m[0]), 0);
		}
		return Var.V3(-MathF.PI / 2, -MathF.Atan2(m[1], m[0]), 0);
	}
	public static float Det(float[] m) => m[0] * (m[4] * m[8] - m[7] * m[5]) - m[3] * (m[1] * m[8] - m[7] * m[2]) + m[6] * (m[1] * m[5] - m[4] * m[2]);
	public static Var Ortho(in Var b)
	{
		F3 x = Norm(Column(b.M, 0)), y = Column(b.M, 1), z = Column(b.M, 2);
		float d = Dot(x, y);
		y = Norm(new F3(y.x - x.x * d, y.y - x.y * d, y.z - x.z * d));
		d = Dot(x, z);
		float e = Dot(y, z);
		z = Norm(new F3(z.x - x.x * d - y.x * e, z.y - x.y * d - y.y * e, z.z - x.z * d - y.z * e));
		return Columns(x, y, z);
	}
	public static float[] Inverse(float[] m)
	{
		float a = m[4] * m[8] - m[5] * m[7], b = m[5] * m[6] - m[3] * m[8], c = m[3] * m[7] - m[4] * m[6], d = m[0] * a + m[1] * b + m[2] * c;
		if (d == 0) return new float[9];
		float s = 1 / d;
		return new[] { a * s, (m[2] * m[7] - m[1] * m[8]) * s, (m[1] * m[5] - m[2] * m[4]) * s, b * s, (m[0] * m[8] - m[2] * m[6]) * s, (m[2] * m[3] - m[0] * m[5]) * s,
			c * s, (m[1] * m[6] - m[0] * m[7]) * s, (m[0] * m[4] - m[1] * m[3]) * s };
	}
	public static float[] Flip(float[] m) => new[] { m[0], m[3], m[6], m[1], m[4], m[7], m[2], m[5], m[8] };
	public static Var Invert(in Var t, bool affine)
	{
		var r = Var.Box(Var.BASIS, affine ? Inverse(t.M) : Flip(t.M));
		if (t.K_ == Var.BASIS) return r;
		F3 o = Origin(t);
		return Place(r, Turn(r.M, new F3(-o.x, -o.y, -o.z)));
	}
	public static F3 Size(float[] m)
	{
		float s = Det(m) < 0 ? -1 : 1;
		F3 x = Column(m, 0), y = Column(m, 1), z = Column(m, 2);
		return new F3(s * MathF.Sqrt(Dot(x, x)), s * MathF.Sqrt(Dot(y, y)), s * MathF.Sqrt(Dot(z, z)));
	}
	public static Var Look(F3 dir, F3 up, bool front)
	{
		F3 z = Norm(dir);
		if (!front) z = new F3(-z.x, -z.y, -z.z);
		F3 x = Cross(up, z);
		if (Dot(x, x) < 1e-12f) x = Math.Abs(z.x) < 0.9f ? Cross(new F3(1, 0, 0), z) : Cross(new F3(0, 0, 1), z);
		x = Norm(x);
		return Columns(x, Cross(z, x), z);
	}
	public static Var ScaleRows(in Var b, F3 s)
	{
		var m = (float[])b.M.Clone();
		for (int i = 0; i < 3; i++) { m[i] *= s.x; m[3 + i] *= s.y; m[6 + i] *= s.z; }
		if (m.Length > 9) { m[9] *= s.x; m[10] *= s.y; m[11] *= s.z; }
		return Var.Box(b.K_, m);
	}
	public static Var ScaleColumns(in Var b, F3 s)
	{
		var m = (float[])b.M.Clone();
		for (int i = 0; i < 3; i++) { m[i * 3] *= s.x; m[i * 3 + 1] *= s.y; m[i * 3 + 2] *= s.z; }
		return Var.Box(b.K_, m);
	}
	public static Var Blend(in Var a, in Var b, float t)
	{
		F3 s = Size(a.M), e = Size(b.M);
		var q = NormQuat(Slerp(ToQuat(BasisOf(a)), ToQuat(BasisOf(b)), t));
		var r = ScaleColumns(FromQuat(q), new F3(s.x + (e.x - s.x) * t, s.y + (e.y - s.y) * t, s.z + (e.z - s.z) * t));
		if (a.K_ == Var.BASIS) return r;
		F3 o = Origin(a), p = Origin(b);
		return Place(r, new F3(o.x + (p.x - o.x) * t, o.y + (p.y - o.y) * t, o.z + (p.z - o.z) * t));
	}
}
}
