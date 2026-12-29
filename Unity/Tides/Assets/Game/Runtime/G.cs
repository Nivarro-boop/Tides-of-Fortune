using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace TidesRuntime
{
/// <summary>Bits for the callbacks a class really implements.</summary>
public static class Hook
{
	public const int process = 1, physics_process = 2, input = 4, unhandled_input = 8, draw = 16, gui_input = 32;
}

/// <summary>Functions available everywhere in the game code.</summary>
public static partial class G
{
	public static Var Nil => default;
	public const double PI = Math.PI, TAU = 2 * Math.PI, INF = double.PositiveInfinity, NAN = double.NaN;
	/// <summary>Receives every text line and every fault; set by the program that hosts the game.</summary>
	public static Action<string> Out = Console.WriteLine;
	public static Action<string> Err = s => Console.Error.WriteLine(s);
	public static int Faults;
	static readonly ConcurrentDictionary<string, int> seen = new ConcurrentDictionary<string, int>();

	/// <summary>A mistake in the game code: reported once per place, the game goes on.</summary>
	public static void Fault(string what)
	{
		System.Threading.Interlocked.Increment(ref Faults);
		var t = new System.Diagnostics.StackTrace(1, true).ToString().Replace("\r", "").Split('\n');
		var b = new StringBuilder("SCRIPT ERROR: ").Append(what);
		int rows = 0;
		foreach (var l in t)
		{
			if (l.Contains("TidesRuntime.G.") || l.Contains("TidesRuntime.Dict") || l.Contains("TidesRuntime.Seq") || l.Contains("TidesRuntime.Var.") || l.Contains("TidesRuntime.Var&") || l.Trim() == "") continue;
			b.Append("\n  ").Append(l.Trim());
			if (++rows == 6) break;
		}
		var s = b.ToString();
		if (seen.AddOrUpdate(s, 1, (k, n) => n + 1) == 1) Err(s);
	}

	// ------------------------------------------------ language
	public static bool T(in Var v) => v.K_ == Var.BOOL ? v.N_ != 0 : v.Ok;
	public static bool T(bool v) => v;
	public static bool T(long v) => v != 0;
	public static bool T(double v) => v != 0;
	public static long L(in Var v) => v.I;
	public static Walk Iter(in Var v) => new Walk(v);
	public static Var A() => new Arr();
	public static Var A(params Var[] v) => new Arr(v);
	public static Var D() => new Dict();
	public static Var D(params Var[] v)
	{
		var d = new Dict();
		for (int i = 0; i < v.Length; i += 2) d.Set(v[i], v[i + 1]);
		return d;
	}
	public static bool In(in Var a, in Var b)
	{
		if (b.K_ == Var.DICT) return b.Map.Has(a);
		if (b.O_ is Seq s) return s.Find(a) >= 0;
		if (b.K_ == Var.STRING) return ((string)b.O_).Contains(a.Str);
		if (b.K_ == Var.OBJECT) return Reflect.Has((Obj)b.O_, a.Str);
		Fault("'in' on " + TypeName(b.K_));
		return false;
	}
	public static Var Shl(in Var a, in Var b) => a.I << (int)b.I;
	public static Var Shr(in Var a, in Var b) => a.I >> (int)b.I;
	public static Var Arg(Var[] a, int i) => i < a.Length ? a[i] : default;
	public static Var Lam(Func<Var[], Var> f) => new Fn(f);
	public static Var LamCo(Func<Var[], System.Threading.Tasks.Task<Var>> f) => new Fn(a => Co.Run(f(a)));
	public static Var sfn(Type t, string name) => new Fn(t, name);
	public static Var script(Type t) => Classes.Script(t);
	public static Var load(in Var path) => ResourceLoader.load(path);
	/// <summary>Name to number table of an enumeration.</summary>
	public static Var enumeration(Type t)
	{
		var d = new Dict();
		foreach (var f in t.GetFields()) if (f.IsLiteral) d.Set((Var)f.Name, Convert.ToInt64(f.GetRawConstantValue()));
		return d;
	}

	// ------------------------------------------------ constructors
	public static Var Vec2() => Var.V2(0, 0);
	public static Var Vec2(in Var x, in Var y) => Var.V2((float)x.R, (float)y.R);
	public static Var Vec2(in Var v) => Var.V2(v.X_, v.Y_);
	public static Var Vec2i() => Var.V2i(0, 0);
	public static Var Vec2i(in Var x, in Var y) => Var.V2i(x.I, y.I);
	public static Var Vec2i(in Var v) => Var.V2i((long)v.X_, (long)v.Y_);
	public static Var Vec3() => Var.V3(0, 0, 0);
	public static Var Vec3(in Var x, in Var y, in Var z) => Var.V3((float)x.R, (float)y.R, (float)z.R);
	public static Var Vec3(in Var v) => Var.V3(v.X_, v.Y_, v.Z_);
	public static Var Vec3i(in Var x, in Var y, in Var z) => Var.F(Var.VEC3I, x.I, y.I, z.I);
	public static Var Vec4(in Var x, in Var y, in Var z, in Var w) => Var.F(Var.VEC4, (float)x.R, (float)y.R, (float)z.R, (float)w.R);
	public static Var Box2() => Var.F(Var.RECT2, 0, 0);
	public static Var Box2(in Var p, in Var s) => Var.F(Var.RECT2, p.X_, p.Y_, s.X_, s.Y_);
	public static Var Box2(in Var v) => Var.F(Var.RECT2, v.X_, v.Y_, v.Z_, v.W_);
	public static Var Box2(in Var x, in Var y, in Var w, in Var h) => Var.F(Var.RECT2, (float)x.R, (float)y.R, (float)w.R, (float)h.R);
	public static Var Box3(in Var p, in Var s) => Var.Box(Var.AABB, new[] { p.X_, p.Y_, p.Z_, s.X_, s.Y_, s.Z_ });
	public static Var Col() => Var.Col(0, 0, 0);
	public static Var Col(in Var r, in Var g, in Var b) => Var.Col((float)r.R, (float)g.R, (float)b.R);
	public static Var Col(in Var r, in Var g, in Var b, in Var a) => Var.Col((float)r.R, (float)g.R, (float)b.R, (float)a.R);
	public static Var Col(in Var c) => c.K_ == Var.COLOR ? c : Color.Parse(c.Str);
	public static Var Col(in Var c, in Var a) { Var r = Col(c); r.W_ = (float)a.R; return r; }
	public static Var Quat() => Var.F(Var.QUAT, 0, 0, 0, 1);
	public static Var Quat(in Var x, in Var y, in Var z, in Var w) => Var.F(Var.QUAT, (float)x.R, (float)y.R, (float)z.R, (float)w.R);
	public static Var Quat(in Var axis, in Var angle) => angle.K_ == Var.VEC3 ? Mats.FromArc(axis.P3, angle.P3) : Mats.FromAxis(axis.P3, (float)angle.R);
	public static Var Quat(in Var basis) => basis.K_ == Var.QUAT ? basis : Mats.ToQuat(basis);
	public static Var Frame3() => Mats.Identity();
	public static Var Frame3(in Var q) => q.K_ == Var.QUAT ? Mats.FromQuat(q) : q;
	public static Var Frame3(in Var axis, in Var angle) => Mats.FromQuat(Mats.FromAxis(axis.P3, (float)angle.R));
	public static Var Frame3(in Var x, in Var y, in Var z) => Mats.Columns(x.P3, y.P3, z.P3);
	public static Var Xform() => Mats.Place(Mats.Identity(), default);
	public static Var Xform(in Var b) => b.K_ == Var.XFORM ? b : Mats.Place(b.K_ == Var.QUAT ? Mats.FromQuat(b) : b, default);
	public static Var Xform(in Var b, in Var o) => Mats.Place(b.K_ == Var.QUAT ? Mats.FromQuat(b) : b, o.P3);
	static Var Fill(Seq s, in Var v) { if (v.O_ is Seq q) s.Extend(q); return s; }
	public static Var PackB() => new ListB();
	public static Var PackB(in Var v) => v.O_ is ListB ? v : Fill(new ListB(), v);
	public static Var PackI() => new ListI();
	public static Var PackI(in Var v) => v.O_ is ListI ? v : Fill(new ListI(), v);
	public static Var PackF() => new ListF();
	public static Var PackF(in Var v) => v.O_ is ListF ? v : Fill(new ListF(), v);
	public static Var PackS() => new ListS();
	public static Var PackS(in Var v) => v.O_ is ListS ? v : Fill(new ListS(), v);
	public static Var Pack2() => new List2();
	public static Var Pack2(in Var v) => v.O_ is List2 ? v : Fill(new List2(), v);
	public static Var Pack3() => new List3();
	public static Var Pack3(in Var v) => v.O_ is List3 ? v : Fill(new List3(), v);
	public static Var Pack4() => new List4();
	public static Var Pack4(in Var v) => v.O_ is List4 ? v : Fill(new List4(), v);
	public static Var PackC() => new ListC();
	public static Var PackC(in Var v) => v.O_ is ListC ? v : Fill(new ListC(), v);
	public static Var callable() => new Fn((Func<Var[], Var>)null);
	public static Var callable(in Var o, in Var name) => new Fn((Obj)o.O_, name.Str);
	public static Var dict_copy(in Var v) => v;
	public static Var array_copy(in Var v) => v.O_ is Arr ? v : Fill(new Arr(), v);

	public static Var toint(in Var v) => v.K_ == Var.INT ? v : (Var)v.I;
	public static Var tofloat(in Var v) => v.K_ == Var.FLOAT ? v : (Var)v.R;
	public static Var tobool(in Var v) => v.K_ == Var.BOOL ? v : (Var)v.Ok;
	public static Var type_of(in Var v) => (long)v.K_;

	// ------------------------------------------------ text
	public static Var str(in Var v) => Repr(v);
	public static Var str(params Var[] v) { var b = new StringBuilder(); foreach (var x in v) b.Append(Repr(x)); return b.ToString(); }
	public static Var print(params Var[] v) { var b = new StringBuilder(); foreach (var x in v) b.Append(Repr(x)); Out(b.ToString()); return default; }
	public static Var printerr(params Var[] v) { var b = new StringBuilder(); foreach (var x in v) b.Append(Repr(x)); Err(b.ToString()); return default; }
	public static Var push_error(params Var[] v) { var b = new StringBuilder("ERROR: "); foreach (var x in v) b.Append(Repr(x)); Err(b.ToString()); return default; }
	public static Var push_warning(params Var[] v) { var b = new StringBuilder("WARNING: "); foreach (var x in v) b.Append(Repr(x)); Err(b.ToString()); return default; }
	public static Var assert(in Var ok) { if (!ok.Ok) Fault("Assertion failed"); return default; }
	public static Var assert(in Var ok, in Var text) { if (!ok.Ok) Fault("Assertion failed: " + text.Str); return default; }

	static readonly string[] names = { "Nil", "bool", "int", "float", "String", "Vector2", "Vector2i", "Rect2", "Rect2i", "Vector3", "Vector3i", "Transform2D", "Vector4", "Vector4i", "Plane",
		"Quaternion", "AABB", "Basis", "Transform3D", "Projection", "Color", "StringName", "NodePath", "RID", "Object", "Callable", "Signal", "Dictionary", "Array", "PackedByteArray",
		"PackedInt32Array", "PackedInt64Array", "PackedFloat32Array", "PackedFloat64Array", "PackedStringArray", "PackedVector2Array", "PackedVector3Array", "PackedColorArray", "PackedVector4Array" };
	public static string TypeName(int k) => k >= 0 && k < names.Length ? names[k] : "?" + k;

	static string N(float f) => Text.Real(f, true);
	static void Put(StringBuilder b, in Var v, int depth)
	{
		switch (v.K_)
		{
			case Var.NIL: b.Append("<null>"); return;
			case Var.BOOL: b.Append(v.N_ != 0 ? "true" : "false"); return;
			case Var.INT: b.Append(v.N_); return;
			case Var.FLOAT: b.Append(Text.Real(v.D_)); return;
			case Var.STRING: if (depth > 0) b.Append('"').Append((string)v.O_).Append('"'); else b.Append((string)v.O_); return;
			case Var.VEC2: b.Append('(').Append(N(v.X_)).Append(", ").Append(N(v.Y_)).Append(')'); return;
			case Var.VEC2I: b.Append('(').Append((long)v.X_).Append(", ").Append((long)v.Y_).Append(')'); return;
			case Var.VEC3: b.Append('(').Append(N(v.X_)).Append(", ").Append(N(v.Y_)).Append(", ").Append(N(v.Z_)).Append(')'); return;
			case Var.VEC3I: b.Append('(').Append((long)v.X_).Append(", ").Append((long)v.Y_).Append(", ").Append((long)v.Z_).Append(')'); return;
			case Var.RECT2: b.Append("[P: (").Append(N(v.X_)).Append(", ").Append(N(v.Y_)).Append("), S: (").Append(N(v.Z_)).Append(", ").Append(N(v.W_)).Append(")]"); return;
			case Var.COLOR: b.Append('(').Append(Text.Short(v.X_)).Append(", ").Append(Text.Short(v.Y_)).Append(", ").Append(Text.Short(v.Z_)).Append(", ").Append(Text.Short(v.W_)).Append(')'); return;
			case Var.VEC4: case Var.QUAT:
				b.Append('(').Append(N(v.X_)).Append(", ").Append(N(v.Y_)).Append(", ").Append(N(v.Z_)).Append(", ").Append(N(v.W_)).Append(')'); return;
			case Var.OBJECT: b.Append('<').Append(v.O_.GetType().Name).Append('#').Append(((Obj)v.O_).Id).Append('>'); return;
			case Var.CALLABLE: b.Append(((Fn)v.O_).ToString()); return;
			case Var.SIGNAL: b.Append("[signal]"); return;
			case Var.DICT:
			{
				var d = v.Map;
				if (depth > 16) { b.Append("{...}"); return; }
				if (d.Count == 0) { b.Append("{  }"); return; }
				b.Append("{ ");
				bool first = true;
				for (int i = d.Next(0); i >= 0; i = d.Next(i + 1))
				{
					if (!first) b.Append(", ");
					first = false;
					Put(b, d.KeyAt(i), depth + 1);
					b.Append(": ");
					Put(b, d.ValueAt(i), depth + 1);
				}
				b.Append(" }");
				return;
			}
		}
		if (v.O_ is Seq s)
		{
			if (depth > 16) { b.Append("[...]"); return; }
			b.Append('[');
			for (int i = 0; i < s.Count; i++) { if (i > 0) b.Append(", "); Put(b, s.At(i), depth + 1); }
			b.Append(']');
			return;
		}
		if (v.K_ == Var.BASIS || v.K_ == Var.XFORM)
		{
			for (int i = 0; i < 3; i++) { var c = Mats.Column(v.M, i); b.Append(i == 0 ? "[X: (" : i == 1 ? ", Y: (" : ", Z: (").Append(N(c.x)).Append(", ").Append(N(c.y)).Append(", ").Append(N(c.z)).Append(')'); }
			if (v.K_ == Var.XFORM) b.Append(", O: (").Append(N(v.M[9])).Append(", ").Append(N(v.M[10])).Append(", ").Append(N(v.M[11])).Append(')');
			b.Append(']');
			return;
		}
		if (v.O_ is float[] m) { b.Append('['); for (int i = 0; i < m.Length; i++) { if (i > 0) b.Append(", "); b.Append(N(m[i])); } b.Append(']'); return; }
		b.Append('?');
	}
	public static string Repr(in Var v) { if (v.K_ == Var.STRING) return (string)v.O_; var b = new StringBuilder(); Put(b, v, 0); return b.ToString(); }

	// ------------------------------------------------ numbers
	public static Var sin(in Var v) => Math.Sin(v.R);
	public static Var cos(in Var v) => Math.Cos(v.R);
	public static Var tan(in Var v) => Math.Tan(v.R);
	public static Var asin(in Var v) { double x = v.R; return x <= -1 ? -PI / 2 : x >= 1 ? PI / 2 : Math.Asin(x); }
	public static Var acos(in Var v) { double x = v.R; return x <= -1 ? PI : x >= 1 ? 0.0 : Math.Acos(x); }
	public static Var atan(in Var v) => Math.Atan(v.R);
	public static Var atan2(in Var y, in Var x) => Math.Atan2(y.R, x.R);
	public static Var sqrt(in Var v) => Math.Sqrt(v.R);
	public static Var exp(in Var v) => Math.Exp(v.R);
	public static Var log(in Var v) => Math.Log(v.R);
	public static Var pow(in Var a, in Var b) => Math.Pow(a.R, b.R);
	/// <summary>The ** operator: whole numbers stay whole.</summary>
	public static Var Pow(in Var a, in Var b)
	{
		if (a.K_ == Var.INT && b.K_ == Var.INT) return (long)Math.Pow(a.N_, b.N_);
		return Math.Pow(a.R, b.R);
	}
	public static Var cubic_interpolate(in Var from, in Var to, in Var pre, in Var post, in Var t)
	{
		double a = from.R, b = to.R, p = pre.R, q = post.R, w = t.R;
		return 0.5 * (a * 2.0 + (-p + b) * w + (2.0 * p - 5.0 * a + 4.0 * b - q) * (w * w) + (-p + 3.0 * a - 3.0 * b + q) * (w * w * w));
	}
	public static Var fmod(in Var a, in Var b) => a.R % b.R;
	public static double Fposmod(double a, double b)
	{
		double v = a % b;
		if (v < 0 && b > 0 || v > 0 && b < 0) v += b;
		return v + 0.0;
	}
	public static Var fposmod(in Var a, in Var b) => Fposmod(a.R, b.R);
	public static Var posmod(in Var a, in Var b)
	{
		long x = a.I, y = b.I;
		if (y == 0) { Fault("posmod by zero"); return 0; }
		long v = x % y;
		if (v < 0 && y > 0 || v > 0 && y < 0) v += y;
		return v;
	}
	public static double Round(double v) => Math.Abs(v) >= 4503599627370496.0 ? v : v >= 0 ? Half(v) : -Half(-v);
	static double Half(double v) { double f = Math.Floor(v); return v - f >= 0.5 ? f + 1 : f; }
	static Var Each(in Var v, Func<double, double> f)
	{
		if (v.K_ == Var.INT) return v;
		if (v.IsNum) return f(v.R);
		return Var.F(v.K_, (float)f(v.X_), (float)f(v.Y_), (float)f(v.Z_), (float)f(v.W_));
	}
	public static Var round(in Var v) => Each(v, Round);
	public static Var floor(in Var v) => Each(v, Math.Floor);
	public static Var ceil(in Var v) => Each(v, Math.Ceiling);
	public static Var abs(in Var v) => v.K_ == Var.INT ? Math.Abs(v.N_) : v.IsNum ? Math.Abs(v.D_) : Each(v, Math.Abs);
	public static Var sign(in Var v) => v.K_ == Var.INT ? (Var)(long)Math.Sign(v.N_) : signf(v);
	public static Var roundf(in Var v) => Round(v.R);
	public static Var floorf(in Var v) => Math.Floor(v.R);
	public static Var ceilf(in Var v) => Math.Ceiling(v.R);
	public static Var roundi(in Var v) => Var.Cut(Round(v.R));
	public static Var floori(in Var v) => Var.Cut(Math.Floor(v.R));
	public static Var ceili(in Var v) => Var.Cut(Math.Ceiling(v.R));
	public static Var absf(in Var v) => Math.Abs(v.R);
	public static Var absi(in Var v) => Math.Abs(v.I);
	public static Var signf(in Var v) { double x = v.R; return x > 0 ? 1.0 : x < 0 ? -1.0 : 0.0; }
	public static Var signi(in Var v) => (long)Math.Sign(v.I);
	public static Var maxf(in Var a, in Var b) { double x = a.R, y = b.R; return x > y ? x : y; }
	public static Var minf(in Var a, in Var b) { double x = a.R, y = b.R; return x < y ? x : y; }
	public static Var maxi(in Var a, in Var b) => Math.Max(a.I, b.I);
	public static Var mini(in Var a, in Var b) => Math.Min(a.I, b.I);
	public static Var clampf(in Var v, in Var a, in Var b) { double x = v.R, lo = a.R, hi = b.R; return x < lo ? lo : x > hi ? hi : x; }
	public static Var clampi(in Var v, in Var a, in Var b) { long x = v.I, lo = a.I, hi = b.I; return x < lo ? lo : x > hi ? hi : x; }
	public static Var clamp(in Var v, in Var a, in Var b) => Var.Lt(v, a) ? a : Var.Lt(b, v) ? b : v;
	public static Var max(params Var[] v) { Var r = v[0]; foreach (var x in v) if (Var.Lt(r, x)) r = x; return r; }
	public static Var min(params Var[] v) { Var r = v[0]; foreach (var x in v) if (Var.Lt(x, r)) r = x; return r; }
	public static Var lerpf(in Var a, in Var b, in Var t) { double x = a.R; return x + (b.R - x) * t.R; }
	public static Var lerp(in Var a, in Var b, in Var t) => a.IsNum ? lerpf(a, b, t) : Bi.lerp(a, b, t);
	public static Var inverse_lerp(in Var a, in Var b, in Var v) => (v.R - a.R) / (b.R - a.R);
	public static Var remap(in Var v, in Var a, in Var b, in Var c, in Var d) => c.R + (d.R - c.R) * ((v.R - a.R) / (b.R - a.R));
	public static double AngleGap(double a, double b) { double d = (b - a) % TAU; return 2.0 * d % TAU - d; }
	public static Var angle_difference(in Var a, in Var b) => AngleGap(a.R, b.R);
	public static Var lerp_angle(in Var a, in Var b, in Var t) => a.R + AngleGap(a.R, b.R) * t.R;
	public static Var rotate_toward(in Var a, in Var b, in Var step)
	{
		double d = AngleGap(a.R, b.R), n = Math.Abs(d), lo = n - PI, s = step.R;
		return a.R + (s < lo ? lo : s > n ? n : s) * (d >= 0 ? 1.0 : -1.0);
	}
	public static Var move_toward(in Var a, in Var b, in Var step)
	{
		double x = a.R, y = b.R, s = step.R;
		return Math.Abs(y - x) <= s ? y : x + Math.Sign(y - x) * s;
	}
	public static bool Near(double a, double b)
	{
		if (a == b) return true;
		double t = Math.Max(0.00001 * Math.Abs(a), 0.00001);
		return Math.Abs(a - b) < t;
	}
	public static Var is_equal_approx(in Var a, in Var b) => a.IsNum ? (Var)Near(a.R, b.R) : Bi.is_equal_approx(a, b);
	public static Var is_zero_approx(in Var a) => Math.Abs(a.R) < 0.00001;
	public static Var smoothstep(in Var from, in Var to, in Var v)
	{
		double a = from.R, b = to.R, x = v.R;
		if (Near(a, b)) return a <= b ? (x <= a ? 0.0 : 1.0) : (x <= b ? 1.0 : 0.0);
		x = (x - a) / (b - a);
		x = x < 0 ? 0 : x > 1 ? 1 : x;
		return x * x * (3.0 - 2.0 * x);
	}
	public static Var snappedf(in Var v, in Var step) { double s = step.R; return s == 0 ? v.R : Math.Floor(v.R / s + 0.5) * s; }
	public static Var snapped(in Var v, in Var step) => snappedf(v, step);
	public static Var wrapf(in Var v, in Var a, in Var b)
	{
		double x = v.R, lo = a.R, hi = b.R, range = hi - lo;
		if (Math.Abs(range) < 0.00001) return lo;
		double r = x - range * Math.Floor((x - lo) / range);
		return Near(r, hi) ? lo : r;
	}
	public static Var wrapi(in Var v, in Var a, in Var b) { long lo = a.I, n = b.I - lo; return n == 0 ? lo : lo + ((v.I - lo) % n + n) % n; }
	public static Var pingpong(in Var v, in Var n) { double l = n.R; return l == 0 ? 0.0 : Math.Abs(Fract((v.R - l) / (l * 2.0)) * l * 2.0 - l); }
	static double Fract(double v) => v - Math.Floor(v);
	public static Var ease(in Var v, in Var c)
	{
		double x = v.R, k = c.R;
		x = x < 0 ? 0 : x > 1 ? 1 : x;
		if (k > 0) return k < 1.0 ? 1.0 - Math.Pow(1.0 - x, 1.0 / k) : Math.Pow(x, k);
		if (k < 0) return x < 0.5 ? Math.Pow(x * 2.0, -k) * 0.5 : (1.0 - Math.Pow(1.0 - (x - 0.5) * 2.0, -k)) * 0.5 + 0.5;
		return 0.0;
	}
	public static Var deg_to_rad(in Var v) => v.R * PI / 180.0;
	public static Var rad_to_deg(in Var v) => v.R * 180.0 / PI;
	public static Var db_to_linear(in Var v) => Math.Exp(v.R * 0.11512925464970228420089957273422);
	public static Var linear_to_db(in Var v) => Math.Log(v.R) * 8.6858896380650365530225783783321;
	public static Var is_nan(in Var v) => double.IsNaN(v.R);
	public static Var is_inf(in Var v) => double.IsInfinity(v.R);
	public static Var is_finite(in Var v) => !double.IsNaN(v.R) && !double.IsInfinity(v.R);
	public static Var range(in Var n) => range(0, n, 1);
	public static Var range(in Var a, in Var b) => range(a, b, 1);
	public static Var range(in Var a, in Var b, in Var step)
	{
		var r = new Arr();
		long s = step.I, e = b.I;
		if (s > 0) for (long i = a.I; i < e; i += s) r.Add(i);
		else if (s < 0) for (long i = a.I; i > e; i += s) r.Add(i);
		return r;
	}

	// ------------------------------------------------ chance
	static readonly Pcg dice = new Pcg((ulong)DateTime.Now.Ticks);
	public static Var randf() { lock (dice) return dice.Double(); }
	public static Var randi() { lock (dice) return (long)dice.Next(); }
	public static Var randf_range(in Var a, in Var b) { lock (dice) return dice.Double() * (b.R - a.R) + a.R; }
	public static Var randi_range(in Var a, in Var b) { lock (dice) return dice.Range(a.I, b.I); }
	public static Var randomize() { lock (dice) dice.Seed((ulong)DateTime.Now.Ticks); return default; }
	public static Var hash(in Var v) => (long)Hash.Of(v, 0);

	// ------------------------------------------------ objects and bytes
	public static Var is_instance_valid(in Var v) => v.K_ == Var.OBJECT && !((Obj)v.O_).freed;
	public static Var weakref(in Var v) => new WeakRef(v);
	public static Var var_to_bytes(in Var v) => new ListB(Packet.Write(v));
	public static Var bytes_to_var(in Var v) => Packet.Read(((ListB)v.O_).a, v.List.Count);
	public static Var var_to_str(in Var v) => Repr(v);
}

/// <summary>Function as a value: closure, method of an object or static method, with extra arguments at the end.</summary>
public sealed class Fn
{
	readonly Func<Var[], Var> f;
	readonly Obj owner;
	readonly Type type;
	readonly string name;
	readonly Var[] tail;
	static readonly Var[] none = new Var[0];

	public Fn(Func<Var[], Var> f) { this.f = f; tail = none; }
	public Fn(Obj o, string n) { owner = o; name = n; tail = none; }
	public Fn(Type t, string n) { type = t; name = n; tail = none; }
	Fn(Fn b, Var[] more) { f = b.f; owner = b.owner; type = b.type; name = b.name; tail = Join(more, b.tail); }
	static Var[] Join(Var[] a, Var[] b)
	{
		if (b.Length == 0) return a;
		if (a.Length == 0) return b;
		var r = new Var[a.Length + b.Length];
		a.CopyTo(r, 0);
		b.CopyTo(r, a.Length);
		return r;
	}
	public bool Valid => f != null || type != null || owner != null && !owner.freed;
	public Obj Owner => owner;
	public string Name => name ?? "lambda";
	public Fn Bind(Var[] more) => new Fn(this, more);
	public Var Call(params Var[] a)
	{
		var all = Join(a, tail);
		if (f != null) return f(all);
		if (owner != null)
		{
			if (owner.freed) return default;
			return Reflect.Call(owner, name, all);
		}
		if (type != null) return Reflect.CallStatic(type, name, all);
		G.Fault("Call of an empty function");
		return default;
	}
	public bool Same(Fn b)
	{
		if (ReferenceEquals(this, b)) return true;
		if (f != b.f || !ReferenceEquals(owner, b.owner) || type != b.type || name != b.name || tail.Length != b.tail.Length) return false;
		for (int i = 0; i < tail.Length; i++) if (!Var.Eq(tail[i], b.tail[i])) return false;
		return true;
	}
	public int Hash => (f != null ? f.GetHashCode() : 0) ^ (name != null ? name.GetHashCode() : 0) ^ (owner != null ? owner.Id.GetHashCode() : 0);
	public override string ToString() => (owner != null ? owner.GetType().Name : type != null ? type.Name : "") + "::" + Name;
}

/// <summary>Named event of an object.</summary>
public sealed class Signal
{
	public readonly string name;
	struct Link { public Fn f; public long flags; }
	List<Link> links;
	List<Action<Var>> waiting;
	public Signal(string n) { name = n; }
	public Var connect(Var f) => connect(f, 0);
	public Var connect(Var f, Var flags)
	{
		links = links ?? new List<Link>();
		links.Add(new Link { f = (Fn)f.O_, flags = flags.I });
		return 0;
	}
	public Var disconnect(Var f) { links?.RemoveAll(l => l.f.Same((Fn)f.O_)); return default; }
	public Var is_connected(Var f) => links != null && links.Exists(l => l.f.Same((Fn)f.O_));
	public Var get_connections() { var r = new Arr(); if (links != null) foreach (var l in links) r.Add(l.f); return r; }
	public Var emit(params Var[] a)
	{
		if (links != null && links.Count > 0)
		{
			foreach (var l in links.ToArray())
			{
				if (!l.f.Valid) { links.Remove(l); continue; }
				if ((l.flags & 4) != 0) links.Remove(l);
				if ((l.flags & 1) != 0) { var f = l.f; Late.Add(() => f.Call(a)); }
				else l.f.Call(a);
			}
		}
		if (waiting != null && waiting.Count > 0)
		{
			var w = waiting;
			waiting = null;
			Var v = a.Length == 0 ? default : a.Length == 1 ? a[0] : new Arr(a);
			foreach (var k in w) k(v);
		}
		return default;
	}
	public void Once(Action<Var> f) { waiting = waiting ?? new List<Action<Var>>(); waiting.Add(f); }
}

/// <summary>Calls put off until the end of the frame.</summary>
public static class Late
{
	static readonly ConcurrentQueue<Action> queue = new ConcurrentQueue<Action>();
	public static void Add(Action a) => queue.Enqueue(a);
	public static void Run()
	{
		for (int i = 0; i < 100000 && queue.TryDequeue(out var a); i++)
		{
			try { a(); }
			catch (Exception e) { G.Err("SCRIPT ERROR: " + e); G.Faults++; }
		}
	}
}

/// <summary>Functions that wait for an event.</summary>
public static class Co
{
	public sealed class State : Obj { public bool done; public Var value; public Signal completed = new Signal("completed"); }

	public static Var Run(System.Threading.Tasks.Task<Var> t)
	{
		if (t.IsFaulted) { G.Err("SCRIPT ERROR: " + t.Exception.InnerException); G.Faults++; return default; }
		if (t.IsCompleted) return t.Result;
		var s = new State();
		t.ContinueWith(k =>
		{
			if (k.IsFaulted) { G.Err("SCRIPT ERROR: " + k.Exception.InnerException); G.Faults++; }
			else s.value = k.Result;
			s.done = true;
			s.completed.emit(s.value);
		}, System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously);
		return s;
	}

	public static Waiter Wait(in Var v)
	{
		if (v.O_ is Signal s) return new Waiter(s);
		if (v.O_ is State t) return t.done ? new Waiter(t.value) : new Waiter(t.completed);
		return new Waiter(v);
	}

	public sealed class Waiter : System.Runtime.CompilerServices.INotifyCompletion
	{
		readonly Signal s;
		Var value;
		public Waiter(Signal s) { this.s = s; }
		public Waiter(in Var v) { value = v; }
		public Waiter GetAwaiter() => this;
		public bool IsCompleted => s == null;
		public Var GetResult() => value;
		public void OnCompleted(Action next) => s.Once(v => { value = v; next(); });
	}
}
}
