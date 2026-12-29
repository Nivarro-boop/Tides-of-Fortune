using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

namespace TidesRuntime
{
/// <summary>Base of everything that is not a plain value.</summary>
public class Obj
{
	public const long NOTIFICATION_PREDELETE = 1;
	static long counter;
	public readonly long Id = System.Threading.Interlocked.Increment(ref counter);
	public bool freed;
	public int hooks;
	Dict meta;

	public Var Me => this;
	public Var fn(string name) => new Fn(this, name);
	public Var get_instance_id() => Id;
	public Var get_script() => Classes.Script(GetType());
	public Var has_method(Var name) => Reflect.Find(GetType(), name.Str, -1) != null;
	public Var get(Var name) => Reflect.Get(this, name.Str);
	public Var set(Var name, Var value) { Reflect.Set(this, name.Str, value); return default; }
	public Var call(Var name) => Reflect.Call(this, name.Str, new Var[0]);
	public Var call(Var name, Var a) => Reflect.Call(this, name.Str, new[] { a });
	public Var call(Var name, Var a, Var b) => Reflect.Call(this, name.Str, new[] { a, b });
	public Var call(Var name, Var a, Var b, Var c) => Reflect.Call(this, name.Str, new[] { a, b, c });
	public Var call(Var name, Var a, Var b, Var c, Var d) => Reflect.Call(this, name.Str, new[] { a, b, c, d });
	public Var call_deferred(Var name) { var n = name.Str; Late.Add(() => { if (!freed) Reflect.Call(this, n, new Var[0]); }); return default; }
	public Var call_deferred(Var name, Var a) { var n = name.Str; Late.Add(() => { if (!freed) Reflect.Call(this, n, new[] { a }); }); return default; }
	public Var call_deferred(Var name, Var a, Var b) { var n = name.Str; Late.Add(() => { if (!freed) Reflect.Call(this, n, new[] { a, b }); }); return default; }
	public Var set_deferred(Var name, Var value) { var n = name.Str; Late.Add(() => { if (!freed) Reflect.Set(this, n, value); }); return default; }
	public Var set_meta(Var name, Var value) { meta = meta ?? new Dict(); meta.Set(name, value); return default; }
	public Var get_meta(Var name) => meta == null ? default : meta.Get(name);
	public Var get_meta(Var name, Var other) => meta == null ? other : meta.Get(name, other);
	public Var has_meta(Var name) => meta != null && meta.Has(name);
	public Var remove_meta(Var name) { meta?.Remove(name); return default; }
	public virtual Var free() { freed = true; return default; }
	public virtual Var _notification(Var what) => default;
}

public class RefCounted : Obj
{
}

public class Resource : RefCounted
{
	public Var resource_name = "";
	public Var resource_path = "";
	public Var resource_local_to_scene = false;
	public virtual Var duplicate() => (Var)(Obj)MemberwiseClone();
	public virtual Var duplicate(Var deep) => duplicate();
}

public sealed class WeakRef : RefCounted
{
	readonly WeakReference r;
	public WeakRef(in Var v) { r = new WeakReference(v.O_); }
	public Var get_ref() { var o = r.Target as Obj; return o == null || o.freed ? default : (Var)o; }
}

/// <summary>A class as a value: can create instances and run static functions.</summary>
public sealed class ClassRef : Resource
{
	public readonly Type type;
	public readonly Func<Var[], Obj> make;
	public ClassRef(Type t, string path, Func<Var[], Obj> m) { type = t; resource_path = path; make = m; }
	public Var @new(params Var[] a) => make(a);
}

public static class Classes
{
	static readonly Dictionary<Type, ClassRef> byType = new Dictionary<Type, ClassRef>();
	static readonly Dictionary<string, ClassRef> byPath = new Dictionary<string, ClassRef>();
	public static void Add(Type t, string path, Func<Var[], Obj> make)
	{
		var c = new ClassRef(t, path, make);
		byType[t] = c;
		if (!t.Name.Contains("_")) byPath[path] = c;
	}
	public static Var Script(Type t) => byType.TryGetValue(t, out var c) ? (Var)c : default;
	public static Var Path(string path) => byPath.TryGetValue(path, out var c) ? (Var)c : default;
}

/// <summary>Access by name for callables, tweens and set/get.</summary>
public static class Reflect
{
	abstract class Caller { public abstract Var Run(Obj o, Var[] a); }
	sealed class Caller0<T> : Caller where T : Obj { readonly Func<T, Var> f; public Caller0(MethodInfo m) { f = (Func<T, Var>)Delegate.CreateDelegate(typeof(Func<T, Var>), m); } public override Var Run(Obj o, Var[] a) => f((T)o); }
	sealed class Caller1<T> : Caller where T : Obj { readonly Func<T, Var, Var> f; public Caller1(MethodInfo m) { f = (Func<T, Var, Var>)Delegate.CreateDelegate(typeof(Func<T, Var, Var>), m); } public override Var Run(Obj o, Var[] a) => f((T)o, a[0]); }
	sealed class Caller2<T> : Caller where T : Obj { readonly Func<T, Var, Var, Var> f; public Caller2(MethodInfo m) { f = (Func<T, Var, Var, Var>)Delegate.CreateDelegate(typeof(Func<T, Var, Var, Var>), m); } public override Var Run(Obj o, Var[] a) => f((T)o, a[0], a[1]); }
	sealed class Caller3<T> : Caller where T : Obj { readonly Func<T, Var, Var, Var, Var> f; public Caller3(MethodInfo m) { f = (Func<T, Var, Var, Var, Var>)Delegate.CreateDelegate(typeof(Func<T, Var, Var, Var, Var>), m); } public override Var Run(Obj o, Var[] a) => f((T)o, a[0], a[1], a[2]); }
	sealed class CallerN : Caller
	{
		readonly MethodInfo m;
		readonly bool rest;
		public CallerN(MethodInfo m, bool rest) { this.m = m; this.rest = rest; }
		public override Var Run(Obj o, Var[] a)
		{
			if (rest) return (Var)m.Invoke(o, new object[] { a });
			var p = new object[a.Length];
			for (int i = 0; i < p.Length; i++) p[i] = a[i];
			try { return (Var)m.Invoke(o, p); }
			catch (TargetInvocationException e) { throw e.InnerException; }
		}
	}
	static readonly ConcurrentDictionary<(Type, string, int), Caller> callers = new ConcurrentDictionary<(Type, string, int), Caller>();

	/// <summary>Method by name and number of arguments, -1 for any number.</summary>
	public static MethodInfo Find(Type t, string name, int n)
	{
		MethodInfo best = null;
		foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy))
		{
			if (m.Name != name || m.ReturnType != typeof(Var)) continue;
			var p = m.GetParameters();
			if (n < 0) return m;
			if (p.Length == n && (n == 0 || p[0].ParameterType == typeof(Var))) { if (best == null || best.DeclaringType.IsAssignableFrom(m.DeclaringType)) best = m; }
		}
		if (best == null)
			foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy))
				if (m.Name == name && m.ReturnType == typeof(Var) && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Var[])) return m;
		return best;
	}

	static readonly ConcurrentDictionary<(Type, string), bool> methods = new ConcurrentDictionary<(Type, string), bool>();
	public static bool IsMethod(Type t, string name) => methods.GetOrAdd((t, name), k => Find(k.Item1, k.Item2, -1) != null);

	static Caller Make(Type t, string name, int n)
	{
		var m = Find(t, name, n);
		if (m == null) return null;
		var p = m.GetParameters();
		bool rest = p.Length == 1 && p[0].ParameterType == typeof(Var[]);
		if (!m.IsStatic && !rest && n <= 3)
		{
			var g = n == 0 ? typeof(Caller0<>) : n == 1 ? typeof(Caller1<>) : n == 2 ? typeof(Caller2<>) : typeof(Caller3<>);
			return (Caller)Activator.CreateInstance(g.MakeGenericType(m.DeclaringType), m);
		}
		return new CallerN(m, rest);
	}

	public static Var Call(Obj o, string name, Var[] a)
	{
		var c = callers.GetOrAdd((o.GetType(), name, a.Length), k => Make(k.Item1, k.Item2, k.Item3));
		if (c != null) return c.Run(o, a);
		// Too many arguments: the event passes more than the function wants.
		for (int n = a.Length - 1; n >= 0; n--)
		{
			if (Find(o.GetType(), name, n) == null) continue;
			Array.Resize(ref a, n);
			return Call(o, name, a);
		}
		G.Fault("No function " + name + "/" + a.Length + " on " + o.GetType().Name);
		return default;
	}
	public static Var CallStatic(Type t, string name, Var[] a)
	{
		var c = callers.GetOrAdd((t, name, a.Length), k => Make(k.Item1, k.Item2, k.Item3));
		if (c != null) return c.Run(null, a);
		G.Fault("No function " + name + "/" + a.Length + " on " + t.Name);
		return default;
	}

	static readonly ConcurrentDictionary<(Type, string), MemberInfo> members = new ConcurrentDictionary<(Type, string), MemberInfo>();
	static MemberInfo Member(Type t, string name) => members.GetOrAdd((t, name), k =>
	{
		for (var c = k.Item1; c != null; c = c.BaseType)
		{
			var f = c.GetField(k.Item2, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
			if (f != null) return f;
			var p = c.GetProperty(k.Item2, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
			if (p != null) return p;
		}
		return null;
	});
	public static bool Has(Obj o, string name) => Member(o.GetType(), name) != null;
	public static Var GetStatic(Type t, string name)
	{
		var m = Member(t, name);
		var n = m == null ? t.GetNestedType(name) : null;
		if (n != null) return G.enumeration(n);
		if (m == null) { G.Fault("No '" + name + "' in class " + t.Name); return default; }
		return Read(m, null);
	}
	public static Var Get(Obj o, string name) => Read(Member(o.GetType(), name), o);
	static Var Read(MemberInfo m, Obj o)
	{
		if (m is FieldInfo f) { var v = f.GetValue(o); return v is Var x ? x : v is long l ? l : v is double d ? d : v is bool b ? (Var)b : default; }
		if (m is PropertyInfo p) return (Var)p.GetValue(o, null);
		return default;
	}
	public static void Set(Obj o, string name, in Var value)
	{
		int cut = name.IndexOf(':');
		if (cut < 0) cut = name.IndexOf('/') > 0 && Member(o.GetType(), name) == null ? -2 : -1;
		if (cut > 0)
		{
			var head = name.Substring(0, cut);
			Var v = Get(o, head);
			if (v.K_ == Var.OBJECT) { Set((Obj)v.O_, name.Substring(cut + 1), value); return; }
			Parts.Set(ref v, new Key(name.Substring(cut + 1)), value);
			Set(o, head, v);
			return;
		}
		var m = Member(o.GetType(), name);
		if (m is FieldInfo f) f.SetValue(o, value);
		else if (m is PropertyInfo p) p.SetValue(o, value, null);
		else if (o is ISetAny any) any.SetAny(name, value);
		else G.Fault("No property " + name + " on " + o.GetType().Name);
	}
	/// <summary>Reads "position:y" too.</summary>
	public static Var Path(Obj o, string name)
	{
		int cut = name.IndexOf(':');
		if (cut < 0) return Member(o.GetType(), name) == null && o is ISetAny any ? any.GetAny(name) : Get(o, name);
		Var v = Get(o, name.Substring(0, cut));
		if (v.K_ == Var.OBJECT) return Path((Obj)v.O_, name.Substring(cut + 1));
		return Parts.Get(v, new Key(name.Substring(cut + 1)));
	}
}

/// <summary>Objects with open-ended property names, for example shader parameters.</summary>
public interface ISetAny
{
	void SetAny(string name, in Var v);
	Var GetAny(string name);
}
}
