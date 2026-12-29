using System;
using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>Common face of the list kinds.</summary>
public abstract class Seq
{
	public int Count;
	public abstract int Kind { get; }
	public abstract Var At(int i);
	public abstract void Put(int i, in Var v);
	public abstract void Resize(int n);
	public abstract void Move(int from, int to, int n);
	public abstract Seq Empty();

	int Index(in Var k)
	{
		long i = k.I;
		if (i < 0) i += Count;
		if (i < 0 || i >= Count) { G.Fault("List index " + k.I + " out of range, size " + Count); return -1; }
		return (int)i;
	}
	public Var Read(in Var k)
	{
		if (k.K_ == Var.INT && (ulong)k.N_ < (ulong)Count) return At((int)k.N_);
		int i = Index(k);
		return i < 0 ? default : At(i);
	}
	public void Write(in Var k, in Var v)
	{
		int i = Index(k);
		if (i >= 0) Put(i, v);
	}
	public void Add(in Var v) { Resize(Count + 1); Put(Count - 1, v); }
	public void Insert(int i, in Var v)
	{
		Resize(Count + 1);
		Move(i, i + 1, Count - 1 - i);
		Put(i, v);
	}
	public void RemoveAt(int i)
	{
		if (i < 0) i += Count;
		if (i < 0 || i >= Count) { G.Fault("remove_at out of range"); return; }
		Move(i + 1, i, Count - i - 1);
		Resize(Count - 1);
	}
	public virtual void Extend(Seq b)
	{
		int n = b.Count, at = Count;
		Resize(at + n);
		for (int i = 0; i < n; i++) Put(at + i, b.At(i));
	}
	public Seq Slice(int a, int b, int step = 1)
	{
		var r = Empty();
		if (step > 0) for (int i = a; i < b; i += step) r.Add(At(i));
		else for (int i = a; i > b; i += step) r.Add(At(i));
		return r;
	}
	public Seq Copy() { var r = Empty(); r.Extend(this); return r; }
	public int Find(in Var v, int from = 0)
	{
		if (from < 0) from = Math.Max(0, from + Count);
		for (int i = from; i < Count; i++) if (Var.Eq(At(i), v)) return i;
		return -1;
	}
	public bool Same(Seq b)
	{
		if (Count != b.Count || Kind != b.Kind) return false;
		for (int i = 0; i < Count; i++) if (!Var.Eq(At(i), b.At(i))) return false;
		return true;
	}
	public void Reverse()
	{
		for (int i = 0, j = Count - 1; i < j; i++, j--) { Var t = At(i); Put(i, At(j)); Put(j, t); }
	}
}

/// <summary>List of any values.</summary>
public sealed class Arr : Seq
{
	public Var[] a;
	static readonly Var[] none = new Var[0];
	public Arr() { a = none; }
	public Arr(Var[] v) { a = v; Count = v.Length; }
	public override int Kind => Var.ARRAY;
	public override Var At(int i) => a[i];
	public override void Put(int i, in Var v) { a[i] = v; }
	public override void Resize(int n)
	{
		if (n > a.Length) Array.Resize(ref a, Math.Max(n, a.Length < 4 ? 4 : a.Length * 2));
		if (n < Count) Array.Clear(a, n, Count - n);
		Count = n;
	}
	public override void Move(int from, int to, int n) { Array.Copy(a, from, a, to, n); }
	public override Seq Empty() => new Arr();
	public override void Extend(Seq b)
	{
		if (!(b is Arr q)) { base.Extend(b); return; }
		int n = q.Count, at = Count;
		Resize(at + n);
		Array.Copy(q.a, 0, a, at, n);
	}
}

/// <summary>Packed list of one element type.</summary>
public abstract class Pack<T> : Seq
{
	public T[] a = new T[0];
	protected abstract T From(in Var v);
	protected abstract Var To(T v);
	public override Var At(int i) => To(a[i]);
	public override void Put(int i, in Var v) { a[i] = From(v); }
	public override void Resize(int n)
	{
		if (n > a.Length) Array.Resize(ref a, Math.Max(n, a.Length < 8 ? Math.Max(8, n) : a.Length * 2));
		if (n < Count) Array.Clear(a, n, Count - n);
		Count = n;
	}
	public override void Move(int from, int to, int n) { Array.Copy(a, from, a, to, n); }
	public override void Extend(Seq b)
	{
		if (!(b is Pack<T> q)) { base.Extend(b); return; }
		int n = q.Count, at = Count;
		Resize(at + n);
		Array.Copy(q.a, 0, a, at, n);
	}
	public void Push(T v) { if (Count == a.Length) Array.Resize(ref a, Count < 8 ? 8 : Count * 2); a[Count++] = v; }
	public T[] Exact() { if (a.Length != Count) Array.Resize(ref a, Count); return a; }
	public void Take(T[] v) { a = v; Count = v.Length; }
}

public sealed class ListB : Pack<byte>
{
	public ListB() { }
	public ListB(byte[] v) { Take(v); }
	public override int Kind => Var.PBYTE;
	protected override byte From(in Var v) => (byte)v.I;
	protected override Var To(byte v) => (long)v;
	public override Seq Empty() => new ListB();
}
public sealed class ListI : Pack<int>
{
	public override int Kind => Var.PINT;
	protected override int From(in Var v) => (int)v.I;
	protected override Var To(int v) => (long)v;
	public override Seq Empty() => new ListI();
}
public sealed class ListF : Pack<float>
{
	public override int Kind => Var.PFLOAT;
	protected override float From(in Var v) => (float)v.R;
	protected override Var To(float v) => v;
	public override Seq Empty() => new ListF();
}
public sealed class ListS : Pack<string>
{
	public ListS() { }
	public ListS(string[] v) { Take(v); }
	public override int Kind => Var.PSTRING;
	protected override string From(in Var v) => v.Str;
	protected override Var To(string v) => v;
	public override Seq Empty() => new ListS();
}
public sealed class List2 : Pack<F2>
{
	public override int Kind => Var.PVEC2;
	protected override F2 From(in Var v) => new F2(v.X_, v.Y_);
	protected override Var To(F2 v) => Var.V2(v.x, v.y);
	public override Seq Empty() => new List2();
}
public sealed class List3 : Pack<F3>
{
	public override int Kind => Var.PVEC3;
	protected override F3 From(in Var v) => new F3(v.X_, v.Y_, v.Z_);
	protected override Var To(F3 v) => Var.V3(v.x, v.y, v.z);
	public override Seq Empty() => new List3();
}
public sealed class List4 : Pack<F4>
{
	public override int Kind => Var.PVEC4;
	protected override F4 From(in Var v) => new F4(v.X_, v.Y_, v.Z_, v.W_);
	protected override Var To(F4 v) => Var.F(Var.VEC4, v.x, v.y, v.z, v.w);
	public override Seq Empty() => new List4();
}
public sealed class ListC : Pack<F4>
{
	public override int Kind => Var.PCOLOR;
	protected override F4 From(in Var v) => new F4(v.X_, v.Y_, v.Z_, v.W_);
	protected override Var To(F4 v) => Var.F(Var.COLOR, v.x, v.y, v.z, v.w);
	public override Seq Empty() => new ListC();
}

/// <summary>Dictionary that keeps the order of insertion.</summary>
public sealed class Dict
{
	struct Entry { public Var key, value; public int hash, next; }
	Entry[] e;
	int[] slots;
	int used;
	public int Count;
	const int DEAD = -7;

	public Dict() { e = new Entry[4]; }

	public static int HashOf(string s) => s.GetHashCode();
	public static int HashOf(in Var v)
	{
		switch (v.K_)
		{
			case Var.STRING: return ((string)v.O_).GetHashCode();
			case Var.INT: case Var.BOOL: return (int)v.N_ ^ (int)(v.N_ >> 32) * 397;
			case Var.FLOAT: return v.D_ == 0 ? 1 : v.D_.GetHashCode();
			case Var.OBJECT: case Var.SIGNAL: return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(v.O_);
			case Var.CALLABLE: return ((Fn)v.O_).Hash;
			case Var.NIL: return 0;
			case Var.DICT: return v.Map.Count * 31 + 5;
			case Var.BASIS: case Var.XFORM: case Var.AABB: case Var.XFORM2: { int h = v.K_; foreach (float f in v.M) h = h * 31 + f.GetHashCode(); return h; }
		}
		if (v.O_ is Seq s) { int h = s.Count; for (int i = 0; i < s.Count; i++) h = h * 31 + HashOf(s.At(i)); return h; }
		return ((v.X_ + 0f).GetHashCode() * 397 ^ (v.Y_ + 0f).GetHashCode()) * 397 ^ (v.Z_ + 0f).GetHashCode() * 31 ^ (v.W_ + 0f).GetHashCode();
	}

	static bool Match(in Var a, in Var b) => a.K_ == b.K_ && Var.Eq(a, b);

	int Seek(in Var k, int h)
	{
		if (slots == null)
		{
			for (int i = 0; i < used; i++) if (e[i].hash == h && e[i].next != DEAD && Match(e[i].key, k)) return i;
			return -1;
		}
		for (int i = slots[(h & 0x7fffffff) % slots.Length] - 1; i >= 0; i = e[i].next) if (e[i].hash == h && Match(e[i].key, k)) return i;
		return -1;
	}
	int Seek(Key k)
	{
		int h = k.hash;
		if (slots == null)
		{
			for (int i = 0; i < used; i++) if (e[i].hash == h && e[i].next != DEAD && (ReferenceEquals(e[i].key.O_, k.s) || e[i].key.O_ is string s && s == k.s)) return i;
			return -1;
		}
		for (int i = slots[(h & 0x7fffffff) % slots.Length] - 1; i >= 0; i = e[i].next)
			if (e[i].hash == h && (ReferenceEquals(e[i].key.O_, k.s) || e[i].key.O_ is string s && s == k.s)) return i;
		return -1;
	}

	void Rebuild(int size)
	{
		var n = new Entry[size];
		int j = 0;
		for (int i = 0; i < used; i++) if (e[i].next != DEAD) { n[j] = e[i]; n[j].next = -1; j++; }
		e = n;
		used = j;
		if (size <= 8) { slots = null; return; }
		slots = new int[size * 2 + 1];
		for (int i = 0; i < used; i++)
		{
			int b = (e[i].hash & 0x7fffffff) % slots.Length;
			e[i].next = slots[b] - 1;
			slots[b] = i + 1;
		}
	}

	void Append(in Var k, int h, in Var v)
	{
		if (used == e.Length) Rebuild(Count > e.Length * 3 / 4 ? e.Length * 2 : e.Length);
		int i = used++;
		e[i].key = k;
		e[i].value = v;
		e[i].hash = h;
		e[i].next = -1;
		if (slots != null)
		{
			int b = (h & 0x7fffffff) % slots.Length;
			e[i].next = slots[b] - 1;
			slots[b] = i + 1;
		}
		Count++;
	}

	public Var Get(Key k)
	{
		int i = Seek(k);
		if (i >= 0) return e[i].value;
		G.Fault("No key '" + k.s + "' in dictionary " + Brief());
		return default;
	}
	public Var Get(in Var k)
	{
		int i = Seek(k, HashOf(k));
		if (i >= 0) return e[i].value;
		G.Fault("No key " + G.Repr(k) + " in dictionary " + Brief());
		return default;
	}
	string Brief()
	{
		var s = "";
		for (int i = 0; i < used && s.Length < 90; i++) if (e[i].next != DEAD) s += (s == "" ? "" : ",") + G.Repr(e[i].key);
		return "{" + s + "}";
	}
	public Var Get(in Var k, in Var other)
	{
		int i = Seek(k, HashOf(k));
		return i >= 0 ? e[i].value : other;
	}
	public bool Has(in Var k) => Seek(k, HashOf(k)) >= 0;
	public void Set(Key k, in Var v)
	{
		int i = Seek(k);
		if (i >= 0) e[i].value = v;
		else Append(k.s, k.hash, v);
	}
	public void Set(in Var k, in Var v)
	{
		int h = HashOf(k), i = Seek(k, h);
		if (i >= 0) e[i].value = v;
		else Append(k, h, v);
	}
	public bool Remove(in Var k)
	{
		int h = HashOf(k), i = Seek(k, h);
		if (i < 0) return false;
		if (slots != null)
		{
			int b = (h & 0x7fffffff) % slots.Length;
			if (slots[b] == i + 1) slots[b] = e[i].next + 1;
			else { int j = slots[b] - 1; while (e[j].next != i) j = e[j].next; e[j].next = e[i].next; }
		}
		e[i] = default;
		e[i].next = DEAD;
		Count--;
		if (Count == 0) { used = 0; if (slots != null) Array.Clear(slots, 0, slots.Length); }
		return true;
	}
	public void Clear() { e = new Entry[4]; slots = null; used = 0; Count = 0; }

	/// <summary>Next occupied place from i on, -1 at the end.</summary>
	public int Next(int i) { while (i < used) { if (e[i].next != DEAD) return i; i++; } return -1; }
	public Var KeyAt(int i) => e[i].key;
	public Var ValueAt(int i) => e[i].value;
	public void SetAt(int i, in Var v) { e[i].value = v; }

	public bool Same(Dict b)
	{
		if (Count != b.Count) return false;
		for (int i = Next(0); i >= 0; i = Next(i + 1))
		{
			int j = b.Seek(e[i].key, e[i].hash);
			if (j < 0 || !Var.Eq(e[i].value, b.e[j].value)) return false;
		}
		return true;
	}
	public Dict Copy()
	{
		var r = new Dict();
		for (int i = Next(0); i >= 0; i = Next(i + 1)) r.Append(e[i].key, e[i].hash, e[i].value);
		return r;
	}
}

/// <summary>foreach over a number, a list, a dictionary or a text.</summary>
public struct Walk
{
	readonly object o;
	readonly long n;
	long i;
	Var cur;
	public Walk(in Var v)
	{
		o = v.O_; i = -1; cur = default;
		n = v.K_ == Var.INT ? v.N_ : 0;
		if (v.K_ == Var.FLOAT) n = (long)Math.Ceiling(v.D_);
		if (o == null && !v.IsNum) G.Fault("Cannot loop over " + G.TypeName(v.K_));
	}
	public Walk GetEnumerator() => this;
	public Var Current => cur;
	public bool MoveNext()
	{
		i++;
		if (o == null) { if (i >= n) return false; cur = i; return true; }
		if (o is Arr a) { if (i >= a.Count) return false; cur = a.a[i]; return true; }
		if (o is Seq s) { if (i >= s.Count) return false; cur = s.At((int)i); return true; }
		if (o is Dict d) { i = d.Next((int)i); if (i < 0) return false; cur = d.KeyAt((int)i); return true; }
		if (o is string t) { if (i >= t.Length) return false; cur = t[(int)i].ToString(); return true; }
		G.Fault("Cannot loop over " + o.GetType().Name);
		return false;
	}
}
}
