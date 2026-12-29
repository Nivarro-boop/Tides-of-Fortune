using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TidesRuntime
{
/// <summary>Two, three and four floats as stored in packed lists.</summary>
public struct F2 { public float x, y; public F2(float a, float b) { x = a; y = b; } }
public struct F3 { public float x, y, z; public F3(float a, float b, float c) { x = a; y = b; z = c; } }
public struct F4 { public float x, y, z, w; public F4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }

/// <summary>Member name with its hash, created once per name.</summary>
public sealed class Key
{
	public readonly string s;
	public readonly int hash;
	public Key(string name) { s = string.Intern(name); hash = Dict.HashOf(s); }
}

/// <summary>A value of the game rules: number, text, vector, colour, list, dictionary or object. Vectors are stored inline.</summary>
[StructLayout(LayoutKind.Explicit)]
public partial struct Var : IEquatable<Var>
{
	[FieldOffset(0)] public object O_;
	[FieldOffset(8)] public long N_;
	[FieldOffset(8)] public double D_;
	[FieldOffset(8)] public float X_;
	[FieldOffset(12)] public float Y_;
	[FieldOffset(16)] public float Z_;
	[FieldOffset(20)] public float W_;
	[FieldOffset(24)] public int K_;

	public const int NIL = 0, BOOL = 1, INT = 2, FLOAT = 3, STRING = 4, VEC2 = 5, VEC2I = 6, RECT2 = 7, RECT2I = 8, VEC3 = 9, VEC3I = 10, XFORM2 = 11, VEC4 = 12, PLANE = 14, QUAT = 15,
		AABB = 16, BASIS = 17, XFORM = 18, COLOR = 20, RID = 23, OBJECT = 24, CALLABLE = 25, SIGNAL = 26, DICT = 27, ARRAY = 28, PBYTE = 29, PINT = 30, PLONG = 31, PFLOAT = 32,
		PDOUBLE = 33, PSTRING = 34, PVEC2 = 35, PVEC3 = 36, PCOLOR = 37, PVEC4 = 38;

	// ------------------------------------------------ construction
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Var(long v) { Var r = default; r.N_ = v; r.K_ = INT; return r; }
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Var(int v) { Var r = default; r.N_ = v; r.K_ = INT; return r; }
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Var(double v) { Var r = default; r.D_ = v; r.K_ = FLOAT; return r; }
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Var(float v) { Var r = default; r.D_ = v; r.K_ = FLOAT; return r; }
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Var(bool v) { Var r = default; r.N_ = v ? 1 : 0; r.K_ = BOOL; return r; }
	public static implicit operator Var(string v) { Var r = default; r.O_ = v ?? ""; r.K_ = STRING; return r; }
	public static implicit operator Var(Obj v) { Var r = default; if (v != null) { r.O_ = v; r.K_ = OBJECT; } return r; }
	public static implicit operator Var(Signal v) { Var r = default; if (v != null) { r.O_ = v; r.K_ = SIGNAL; } return r; }
	public static implicit operator Var(Fn v) { Var r = default; if (v != null) { r.O_ = v; r.K_ = CALLABLE; } return r; }
	public static implicit operator Var(Dict v) { Var r = default; if (v != null) { r.O_ = v; r.K_ = DICT; } return r; }
	public static implicit operator Var(Seq v) { Var r = default; if (v != null) { r.O_ = v; r.K_ = v.Kind; } return r; }

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Var V2(float x, float y) { Var r = default; r.X_ = x; r.Y_ = y; r.K_ = VEC2; return r; }
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Var V3(float x, float y, float z) { Var r = default; r.X_ = x; r.Y_ = y; r.Z_ = z; r.K_ = VEC3; return r; }
	public static Var F(int kind, float x, float y, float z = 0, float w = 0) { Var r = default; r.X_ = x; r.Y_ = y; r.Z_ = z; r.W_ = w; r.K_ = kind; return r; }
	/// <summary>Whole-number vectors keep their components as floats; the ranges used here are exact.</summary>
	public static Var V2i(long x, long y) => F(VEC2I, x, y);
	public static Var Col(float r, float g, float b, float a = 1) => F(COLOR, r, g, b, a);
	public static Var Box(int kind, float[] m) { Var r = default; r.O_ = m; r.K_ = kind; return r; }

	// ------------------------------------------------ reading
	public bool IsNum { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => K_ == FLOAT || K_ == INT; }
	/// <summary>Number as double.</summary>
	public double R
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get => K_ == FLOAT ? D_ : K_ == INT ? N_ : Other();
	}
	double Other()
	{
		if (K_ == BOOL) return N_;
		if (K_ == STRING) return Text.ToFloat((string)O_);
		if (K_ != NIL) G.Fault("Not a number: " + G.Repr(this));
		else G.Fault("Number expected, got null");
		return 0;
	}
	/// <summary>Number as integer, decimals cut off.</summary>
	public long I
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get => K_ == INT ? N_ : K_ == FLOAT ? Cut(D_) : K_ == STRING ? Text.ToInt((string)O_) : K_ == BOOL ? N_ : (long)Other();
	}
	public static long Cut(double v) => v >= 9.2233720368547758e18 || v <= -9.2233720368547758e18 || double.IsNaN(v) ? long.MinValue : (long)v;
	public float S { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => (float)R; }
	public string Str => K_ == STRING ? (string)O_ : G.Repr(this);
	public Dict Map => O_ as Dict;
	public Seq List => O_ as Seq;
	public float[] M => (float[])O_;
	public F2 P2 => new F2(X_, Y_);
	public F3 P3 => new F3(X_, Y_, Z_);
	public bool Ok
	{
		get
		{
			switch (K_)
			{
				case NIL: return false;
				case BOOL: case INT: return N_ != 0;
				case FLOAT: return D_ != 0;
				case STRING: return ((string)O_).Length > 0;
				case OBJECT: return !((Obj)O_).freed;
				case DICT: return ((Dict)O_).Count > 0;
				case VEC2: case VEC2I: return X_ != 0 || Y_ != 0;
				case VEC3: case VEC3I: return X_ != 0 || Y_ != 0 || Z_ != 0;
				case CALLABLE: return ((Fn)O_).Valid;
				case SIGNAL: return true;
				case COLOR: return X_ != 0 || Y_ != 0 || Z_ != 0 || W_ != 1;
				default:
					if (O_ is Seq s) return s.Count > 0;
					return O_ != null || X_ != 0 || Y_ != 0 || Z_ != 0 || W_ != 0;
			}
		}
	}

	// ------------------------------------------------ arithmetic
	static Var Bad(string op, in Var a, in Var b)
	{
		G.Fault("Invalid operands " + G.TypeName(a.K_) + " " + op + " " + G.TypeName(b.K_));
		return default;
	}

	public static Var operator +(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ + b.D_; if (b.K_ == INT) return a.D_ + b.N_; return Bad("+", a, b); }
		if (a.K_ == INT) { if (b.K_ == INT) return a.N_ + b.N_; if (b.K_ == FLOAT) return a.N_ + b.D_; return Bad("+", a, b); }
		if (a.K_ == b.K_)
		{
			switch (a.K_)
			{
				case VEC2: return V2(a.X_ + b.X_, a.Y_ + b.Y_);
				case VEC3: return V3(a.X_ + b.X_, a.Y_ + b.Y_, a.Z_ + b.Z_);
				case STRING: return (string)a.O_ + (string)b.O_;
				case VEC2I: case VEC3I: case COLOR: case VEC4: case QUAT: return F(a.K_, a.X_ + b.X_, a.Y_ + b.Y_, a.Z_ + b.Z_, a.W_ + b.W_);
			}
			if (a.O_ is Seq s) { var c = s.Copy(); c.Extend((Seq)b.O_); return c; }
		}
		return Bad("+", a, b);
	}
	public static Var operator +(in Var a, double b) => a.K_ == FLOAT ? a.D_ + b : a.K_ == INT ? a.N_ + b : Bad("+", a, b);
	public static Var operator +(in Var a, long b) => a.K_ == INT ? a.N_ + b : a.K_ == FLOAT ? (Var)(a.D_ + b) : Bad("+", a, b);
	public static Var operator +(double a, in Var b) => b.K_ == FLOAT ? a + b.D_ : b.K_ == INT ? a + b.N_ : Bad("+", a, b);
	public static Var operator +(long a, in Var b) => b.K_ == INT ? a + b.N_ : b.K_ == FLOAT ? (Var)(a + b.D_) : Bad("+", a, b);

	public static Var operator -(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ - b.D_; if (b.K_ == INT) return a.D_ - b.N_; return Bad("-", a, b); }
		if (a.K_ == INT) { if (b.K_ == INT) return a.N_ - b.N_; if (b.K_ == FLOAT) return a.N_ - b.D_; return Bad("-", a, b); }
		if (a.K_ == b.K_)
		{
			switch (a.K_)
			{
				case VEC2: return V2(a.X_ - b.X_, a.Y_ - b.Y_);
				case VEC3: return V3(a.X_ - b.X_, a.Y_ - b.Y_, a.Z_ - b.Z_);
				case VEC2I: case VEC3I: case COLOR: case VEC4: case QUAT: return F(a.K_, a.X_ - b.X_, a.Y_ - b.Y_, a.Z_ - b.Z_, a.W_ - b.W_);
			}
		}
		return Bad("-", a, b);
	}
	public static Var operator -(in Var a, double b) => a.K_ == FLOAT ? a.D_ - b : a.K_ == INT ? a.N_ - b : Bad("-", a, b);
	public static Var operator -(in Var a, long b) => a.K_ == INT ? a.N_ - b : a.K_ == FLOAT ? (Var)(a.D_ - b) : Bad("-", a, b);
	public static Var operator -(double a, in Var b) => b.K_ == FLOAT ? a - b.D_ : b.K_ == INT ? a - b.N_ : Bad("-", a, b);
	public static Var operator -(long a, in Var b) => b.K_ == INT ? a - b.N_ : b.K_ == FLOAT ? (Var)(a - b.D_) : Bad("-", a, b);

	static Var Scale(in Var a, float s)
	{
		switch (a.K_)
		{
			case VEC2: return V2(a.X_ * s, a.Y_ * s);
			case VEC3: return V3(a.X_ * s, a.Y_ * s, a.Z_ * s);
			case COLOR: case VEC4: case QUAT: return F(a.K_, a.X_ * s, a.Y_ * s, a.Z_ * s, a.W_ * s);
			case VEC2I: return V2(a.X_ * s, a.Y_ * s);
			case BASIS: case XFORM: { var m = new float[a.M.Length]; for (int i = 0; i < m.Length; i++) m[i] = a.M[i] * s; return Box(a.K_, m); }
		}
		return Bad("*", a, s);
	}
	static Var ScaleInt(in Var a, long s) => a.K_ == VEC2I || a.K_ == VEC3I ? F(a.K_, a.X_ * s, a.Y_ * s, a.Z_ * s) : Scale(a, s);

	public static Var operator *(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ * b.D_; if (b.K_ == INT) return a.D_ * b.N_; return Scale(b, (float)a.D_); }
		if (a.K_ == INT) { if (b.K_ == INT) return a.N_ * b.N_; if (b.K_ == FLOAT) return a.N_ * b.D_; return ScaleInt(b, a.N_); }
		if (b.K_ == FLOAT) return Scale(a, (float)b.D_);
		if (b.K_ == INT) return ScaleInt(a, b.N_);
		if (a.K_ == b.K_)
		{
			switch (a.K_)
			{
				case VEC2: return V2(a.X_ * b.X_, a.Y_ * b.Y_);
				case VEC3: return V3(a.X_ * b.X_, a.Y_ * b.Y_, a.Z_ * b.Z_);
				case VEC2I: case VEC3I: case COLOR: case VEC4: return F(a.K_, a.X_ * b.X_, a.Y_ * b.Y_, a.Z_ * b.Z_, a.W_ * b.W_);
			}
		}
		if (a.K_ == BASIS || a.K_ == XFORM || a.K_ == QUAT || b.K_ == BASIS || b.K_ == XFORM || a.K_ == XFORM2) return Mats.Mul(a, b);
		return Bad("*", a, b);
	}
	public static Var operator *(in Var a, double b) => a.K_ == FLOAT ? a.D_ * b : a.K_ == INT ? a.N_ * b : Scale(a, (float)b);
	public static Var operator *(in Var a, long b) => a.K_ == INT ? a.N_ * b : a.K_ == FLOAT ? (Var)(a.D_ * b) : ScaleInt(a, b);
	public static Var operator *(double a, in Var b) => b.K_ == FLOAT ? a * b.D_ : b.K_ == INT ? a * b.N_ : Scale(b, (float)a);
	public static Var operator *(long a, in Var b) => b.K_ == INT ? a * b.N_ : b.K_ == FLOAT ? (Var)(a * b.D_) : ScaleInt(b, a);

	static Var Div(long a, long b) { if (b == 0) { G.Fault("Division by zero"); return 0; } return a / b; }
	static Var Split(in Var a, float s)
	{
		switch (a.K_)
		{
			case VEC2: return V2(a.X_ / s, a.Y_ / s);
			case VEC3: return V3(a.X_ / s, a.Y_ / s, a.Z_ / s);
			case COLOR: case VEC4: case QUAT: return F(a.K_, a.X_ / s, a.Y_ / s, a.Z_ / s, a.W_ / s);
			case VEC2I: return V2(a.X_ / s, a.Y_ / s);
		}
		return Bad("/", a, s);
	}
	public static Var operator /(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ / b.D_; if (b.K_ == INT) return a.D_ / b.N_; return Bad("/", a, b); }
		if (a.K_ == INT) { if (b.K_ == INT) return Div(a.N_, b.N_); if (b.K_ == FLOAT) return a.N_ / b.D_; return Bad("/", a, b); }
		if (b.K_ == FLOAT) return Split(a, (float)b.D_);
		if (b.K_ == INT) return a.K_ == VEC2I ? V2i((long)a.X_ / b.N_, (long)a.Y_ / b.N_) : Split(a, b.N_);
		if (a.K_ == b.K_)
		{
			switch (a.K_)
			{
				case VEC2: return V2(a.X_ / b.X_, a.Y_ / b.Y_);
				case VEC3: return V3(a.X_ / b.X_, a.Y_ / b.Y_, a.Z_ / b.Z_);
				case COLOR: case VEC4: return F(a.K_, a.X_ / b.X_, a.Y_ / b.Y_, a.Z_ / b.Z_, a.W_ / b.W_);
			}
		}
		return Bad("/", a, b);
	}
	public static Var operator /(in Var a, double b) => a.K_ == FLOAT ? a.D_ / b : a.K_ == INT ? a.N_ / b : Split(a, (float)b);
	public static Var operator /(in Var a, long b) => a.K_ == INT ? Div(a.N_, b) : a.K_ == FLOAT ? (Var)(a.D_ / b) : a / (Var)b;
	public static Var operator /(double a, in Var b) => b.K_ == FLOAT ? a / b.D_ : b.K_ == INT ? a / b.N_ : Bad("/", a, b);
	public static Var operator /(long a, in Var b) => b.K_ == INT ? Div(a, b.N_) : b.K_ == FLOAT ? (Var)(a / b.D_) : Bad("/", a, b);

	public static Var operator %(in Var a, in Var b)
	{
		if (a.K_ == STRING) return Text.Format((string)a.O_, b);
		if (a.K_ == INT && b.K_ == INT) { if (b.N_ == 0) { G.Fault("Modulo by zero"); return 0; } return b.N_ == -1 ? 0 : a.N_ % b.N_; }
		if (a.K_ == VEC2I && b.K_ == INT) return V2i((long)a.X_ % b.N_, (long)a.Y_ % b.N_);
		return Bad("%", a, b);
	}

	public static Var operator -(in Var a)
	{
		switch (a.K_)
		{
			case FLOAT: return -a.D_;
			case INT: return -a.N_;
			case VEC2: return V2(-a.X_, -a.Y_);
			case VEC3: return V3(-a.X_, -a.Y_, -a.Z_);
			case VEC2I: case VEC3I: case VEC4: case QUAT: case PLANE: return F(a.K_, -a.X_, -a.Y_, -a.Z_, -a.W_);
		}
		return Bad("-", a, a);
	}
	public static Var operator +(in Var a) => a;
	public static Var operator ~(in Var a) => ~a.I;
	public static Var operator &(in Var a, in Var b) => a.I & b.I;
	public static Var operator |(in Var a, in Var b) => a.I | b.I;
	public static Var operator ^(in Var a, in Var b) => a.I ^ b.I;

	// ------------------------------------------------ comparison
	public static bool Eq(in Var a, in Var b)
	{
		if (a.K_ == b.K_)
		{
			switch (a.K_)
			{
				case NIL: return true;
				case BOOL: case INT: return a.N_ == b.N_;
				case FLOAT: return a.D_ == b.D_;
				case STRING: return (object)a.O_ == b.O_ || string.Equals((string)a.O_, (string)b.O_);
				case VEC2: case VEC2I: return a.X_ == b.X_ && a.Y_ == b.Y_;
				case VEC3: case VEC3I: return a.X_ == b.X_ && a.Y_ == b.Y_ && a.Z_ == b.Z_;
				case OBJECT: case SIGNAL: return ReferenceEquals(a.O_, b.O_);
				case CALLABLE: return ((Fn)a.O_).Same((Fn)b.O_);
				case DICT: return ReferenceEquals(a.O_, b.O_) || ((Dict)a.O_).Same((Dict)b.O_);
				case BASIS: case XFORM: case AABB: case XFORM2:
					for (int i = 0; i < a.M.Length; i++) if (a.M[i] != b.M[i]) return false;
					return true;
			}
			if (a.O_ is Seq s) return ReferenceEquals(s, b.O_) || s.Same((Seq)b.O_);
			return a.X_ == b.X_ && a.Y_ == b.Y_ && a.Z_ == b.Z_ && a.W_ == b.W_;
		}
		if (a.K_ == INT && b.K_ == FLOAT) return a.N_ == b.D_;
		if (a.K_ == FLOAT && b.K_ == INT) return a.D_ == b.N_;
		if (a.K_ == NIL && b.K_ == OBJECT) return ((Obj)b.O_).freed;
		if (b.K_ == NIL && a.K_ == OBJECT) return ((Obj)a.O_).freed;
		return false;
	}
	static int Cmp(in Var a, in Var b)
	{
		if (a.K_ == STRING && b.K_ == STRING) return string.CompareOrdinal((string)a.O_, (string)b.O_);
		if (a.K_ == b.K_)
		{
			if (a.K_ == VEC2 || a.K_ == VEC2I) return a.X_ != b.X_ ? a.X_.CompareTo(b.X_) : a.Y_.CompareTo(b.Y_);
			if (a.K_ == VEC3 || a.K_ == VEC3I) return a.X_ != b.X_ ? a.X_.CompareTo(b.X_) : a.Y_ != b.Y_ ? a.Y_.CompareTo(b.Y_) : a.Z_.CompareTo(b.Z_);
			if (a.K_ == BOOL) return a.N_.CompareTo(b.N_);
			if (a.K_ == ARRAY)
			{
				var p = a.List; var q = b.List;
				for (int i = 0; i < p.Count && i < q.Count; i++)
				{
					Var x = p.At(i), y = q.At(i);
					if (Lt(x, y)) return -1;
					if (Lt(y, x)) return 1;
				}
				return p.Count.CompareTo(q.Count);
			}
		}
		Bad("<", a, b);
		return 0;
	}
	public static bool Lt(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ < b.D_; if (b.K_ == INT) return a.D_ < b.N_; }
		else if (a.K_ == INT) { if (b.K_ == INT) return a.N_ < b.N_; if (b.K_ == FLOAT) return a.N_ < b.D_; }
		return Cmp(a, b) < 0;
	}
	public static bool Le(in Var a, in Var b)
	{
		if (a.K_ == FLOAT) { if (b.K_ == FLOAT) return a.D_ <= b.D_; if (b.K_ == INT) return a.D_ <= b.N_; }
		else if (a.K_ == INT) { if (b.K_ == INT) return a.N_ <= b.N_; if (b.K_ == FLOAT) return a.N_ <= b.D_; }
		return Cmp(a, b) <= 0;
	}
	public static bool operator ==(in Var a, in Var b) => Eq(a, b);
	public static bool operator !=(in Var a, in Var b) => !Eq(a, b);
	public static bool operator <(in Var a, in Var b) => Lt(a, b);
	public static bool operator >(in Var a, in Var b) => Lt(b, a);
	public static bool operator <=(in Var a, in Var b) => Le(a, b);
	public static bool operator >=(in Var a, in Var b) => Le(b, a);
	public static bool operator ==(in Var a, long b) => a.K_ == INT ? a.N_ == b : a.K_ == FLOAT && a.D_ == b;
	public static bool operator !=(in Var a, long b) => !(a == b);
	public static bool operator <(in Var a, long b) => a.K_ == INT ? a.N_ < b : a.R < b;
	public static bool operator >(in Var a, long b) => a.K_ == INT ? a.N_ > b : a.R > b;
	public static bool operator <=(in Var a, long b) => a.K_ == INT ? a.N_ <= b : a.R <= b;
	public static bool operator >=(in Var a, long b) => a.K_ == INT ? a.N_ >= b : a.R >= b;
	public static bool operator ==(in Var a, double b) => a.IsNum && a.R == b;
	public static bool operator !=(in Var a, double b) => !(a == b);
	public static bool operator <(in Var a, double b) => a.R < b;
	public static bool operator >(in Var a, double b) => a.R > b;
	public static bool operator <=(in Var a, double b) => a.R <= b;
	public static bool operator >=(in Var a, double b) => a.R >= b;
	public bool Equals(Var b) => Eq(this, b);
	public override bool Equals(object b) => b is Var v && Eq(this, v);
	public override int GetHashCode() => Dict.HashOf(this);
	public override string ToString() => G.Repr(this);

	// ------------------------------------------------ access
	public Var this[Var k]
	{
		get
		{
			if (K_ == DICT) return ((Dict)O_).Get(k);
			if (O_ is Seq s) return s.Read(k);
			switch (K_)
			{
				case STRING:
				{
					var t = (string)O_;
					long i = k.I;
					if (i < 0) i += t.Length;
					if (i < 0 || i >= t.Length) { G.Fault("Text index out of range"); return ""; }
					return t[(int)i].ToString();
				}
				case OBJECT: return Reflect.Get((Obj)O_, k.Str);
				case NIL: G.Fault("Index " + G.Repr(k) + " on null"); return default;
			}
			return k.K_ == STRING ? Parts.Get(this, new Key(k.Str)) : Parts.At(this, (int)k.I);
		}
		set
		{
			if (K_ == DICT) { ((Dict)O_).Set(k, value); return; }
			if (O_ is Seq s) { s.Write(k, value); return; }
			if (K_ == OBJECT) { Reflect.Set((Obj)O_, k.Str, value); return; }
			if (K_ == NIL) { G.Fault("Set index " + G.Repr(k) + " on null"); return; }
			if (k.K_ == STRING) Parts.Set(ref this, new Key(k.Str), value);
			else Parts.Put(ref this, (int)k.I, value);
		}
	}
	/// <summary>Members of classes that the big table does not list, for example tests.</summary>
	static Var Found(in Var v, string name) => v.K_ == OBJECT && v.O_ is Obj o && Reflect.Has(o, name) ? Reflect.Get(o, name) : Lost(v, name);
	static void Put(in Var v, string name, in Var value) { if (v.K_ == OBJECT && v.O_ is Obj o && Reflect.Has(o, name)) Reflect.Set(o, name, value); else Lost(v, name); }
	static Var Ask(in Var v, string name, Var[] a) => v.K_ == OBJECT && v.O_ is Obj o && Reflect.IsMethod(o.GetType(), name) ? Reflect.Call(o, name, a) : Lost(v, name + "()");
	static Var Lost(in Var v, string name)
	{
		if (v.O_ is Obj o && name[name.Length - 1] != ')')
		{
			// A method named without brackets is a function value.
			if (Reflect.IsMethod(o.GetType(), name)) return new Fn(o, name);
			if (o is ISetAny any) return any.GetAny(name);
		}
		G.Fault("No '" + name + "' on " + (v.K_ == OBJECT ? v.O_.GetType().Name : G.TypeName(v.K_)));
		return default;
	}
}

/// <summary>Number and text conversions with the formats of the original game.</summary>
public static class Text
{
	static readonly CultureInfo C = CultureInfo.InvariantCulture;

	public static long ToInt(string s)
	{
		long v = 0;
		bool any = false, neg = false;
		foreach (char c in s)
		{
			if (c >= '0' && c <= '9') { v = v * 10 + (c - '0'); any = true; }
			else if (c == '-' && !any) neg = !neg;
			else if (c == '.') break;
		}
		return neg ? -v : v;
	}

	public static double ToFloat(string s)
	{
		int i = 0, n = s.Length;
		while (i < n && char.IsWhiteSpace(s[i])) i++;
		int a = i;
		if (i < n && (s[i] == '+' || s[i] == '-')) i++;
		if (string.Compare(s, i, "inf", 0, 3, StringComparison.OrdinalIgnoreCase) == 0) return s[a] == '-' ? double.NegativeInfinity : double.PositiveInfinity;
		while (i < n && char.IsDigit(s[i])) i++;
		if (i < n && s[i] == '.') { i++; while (i < n && char.IsDigit(s[i])) i++; }
		if (i < n && (s[i] == 'e' || s[i] == 'E'))
		{
			int k = i + 1;
			if (k < n && (s[k] == '+' || s[k] == '-')) k++;
			if (k < n && char.IsDigit(s[k])) { i = k; while (i < n && char.IsDigit(s[i])) i++; }
		}
		return double.TryParse(s.Substring(a, i - a), NumberStyles.Float, C, out double v) ? v : 0;
	}

	/// <summary>Fixed decimals like printf("%.nf").</summary>
	public static string Fixed(double v, int decimals)
	{
		if (double.IsNaN(v)) return "nan";
		if (double.IsInfinity(v)) return v > 0 ? "inf" : "-inf";
		if (Math.Abs(v) < 7e27 && decimals <= 20)
		{
			// decimal rounds the exact binary value like printf does.
			var t = Exact(v, decimals);
			if (t != null) return t;
		}
		return v.ToString("F" + decimals, C);
	}

	static string Exact(double v, int decimals)
	{
		long bits = BitConverter.DoubleToInt64Bits(v);
		bool neg = bits < 0;
		int e = (int)(bits >> 52 & 0x7ff);
		long m = bits & 0xfffffffffffffL;
		if (e == 0) e++; else m |= 1L << 52;
		e -= 1075;
		var big = new System.Numerics.BigInteger(m) * System.Numerics.BigInteger.Pow(10, decimals);
		System.Numerics.BigInteger q;
		if (e >= 0) q = big << e;
		else
		{
			var half = System.Numerics.BigInteger.One << (-e - 1);
			q = big >> -e;
			var rest = big - (q << -e);
			if (rest > half || rest == half && !q.IsEven) q += 1;
		}
		var s = q.ToString(C);
		if (s.Length <= decimals) s = new string('0', decimals + 1 - s.Length) + s;
		if (decimals > 0) s = s.Substring(0, s.Length - decimals) + "." + s.Substring(s.Length - decimals);
		return neg ? "-" + s : s;
	}

	static string Trim(string s)
	{
		if (s.IndexOf('.') < 0) return s;
		s = s.TrimEnd('0');
		if (s.EndsWith(".")) s = s.Substring(0, s.Length - 1);
		return s == "-0" ? "-0" : s;
	}

	/// <summary>Four decimals at most, as used for colours.</summary>
	public static string Short(double v) { var s = Trim(Fixed(v, 4)); return s.IndexOf('.') < 0 ? s + ".0" : s; }

	/// <summary>Shortest useful text of a number.</summary>
	public static string Real(double v, bool single = false)
	{
		if (double.IsNaN(v)) return "nan";
		if (double.IsInfinity(v)) return v > 0 ? "inf" : "-inf";
		if (Math.Abs(v) < 1e18 && v == (long)v) return ((long)v).ToString(C) + ".0";
		int k = single ? 6 : 14;
		double a = Math.Abs(v);
		if (a > 10) k -= (int)Math.Floor(Math.Log10(a));
		if (k < 0) k = 0;
		var s = Trim(Fixed(v, k));
		return s.IndexOf('.') < 0 ? s + ".0" : s;
	}

	/// <summary>"%d %s %.2f" with one value or a list of values.</summary>
	public static string Format(string f, in Var arg)
	{
		var list = arg.K_ == Var.ARRAY ? arg.List : null;
		var o = new System.Text.StringBuilder(f.Length + 16);
		int next = 0;
		for (int i = 0; i < f.Length; i++)
		{
			char c = f[i];
			if (c != '%') { o.Append(c); continue; }
			i++;
			bool zero = false, left = false, plus = false;
			int width = 0, prec = -1;
			for (; i < f.Length; i++)
			{
				c = f[i];
				if (c == '%') { o.Append('%'); break; }
				if (c == '-') { left = true; continue; }
				if (c == '+') { plus = true; continue; }
				if (c == '.') { prec = 0; continue; }
				if (c >= '0' && c <= '9')
				{
					if (prec >= 0) prec = prec * 10 + (c - '0');
					else if (c == '0' && width == 0) zero = true;
					else width = width * 10 + (c - '0');
					continue;
				}
				Var v = default;
				if (list != null) { if (next < list.Count) v = list.At(next); else G.Fault("Too few values for: " + f); }
				else if (next == 0) v = arg;
				else G.Fault("Too few values for: " + f);
				next++;
				string s;
				bool number = true;
				switch (c)
				{
					case 'd': s = v.I.ToString(C); break;
					case 'f': s = Fixed(v.R, prec < 0 ? 6 : prec); break;
					case 'x': s = v.I.ToString("x", C); break;
					case 'X': s = v.I.ToString("X", C); break;
					case 'c': s = v.IsNum ? char.ConvertFromUtf32((int)v.I) : v.Str; number = false; break;
					default: s = G.Repr(v); number = false; break;
				}
				if (number && plus && s[0] != '-') s = "+" + s;
				if (s.Length < width)
				{
					if (left) s = s.PadRight(width);
					else if (zero && number) { bool sign = s[0] == '-' || s[0] == '+'; s = (sign ? s.Substring(0, 1) : "") + s.Substring(sign ? 1 : 0).PadLeft(width - (sign ? 1 : 0), '0'); }
					else s = s.PadLeft(width);
				}
				o.Append(s);
				break;
			}
		}
		if (list != null && next < list.Count) G.Fault("Too many values for: " + f);
		return o.ToString();
	}
}
}
