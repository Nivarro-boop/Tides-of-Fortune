using System;
using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>Part of the scene tree: name, parent, children and the callbacks per frame.</summary>
public class Node : Obj
{
	public const long NOTIFICATION_WM_CLOSE_REQUEST = 1006, NOTIFICATION_CRASH = 2012, NOTIFICATION_APPLICATION_FOCUS_IN = 2016, NOTIFICATION_APPLICATION_FOCUS_OUT = 2017,
		NOTIFICATION_RESIZED = 40, NOTIFICATION_TRANSFORM_CHANGED = 2000, NOTIFICATION_VISIBILITY_CHANGED = 43,
		PROCESS_MODE_INHERIT = 0, PROCESS_MODE_PAUSABLE = 1, PROCESS_MODE_WHEN_PAUSED = 2, PROCESS_MODE_ALWAYS = 3, PROCESS_MODE_DISABLED = 4,
		INTERNAL_MODE_DISABLED = 0, PHYSICS_INTERPOLATION_MODE_OFF = 2;
	public Var name = "";
	public Var process_mode = PROCESS_MODE_INHERIT, process_priority = 0, process_physics_priority = 0, scene_file_path = "", owner, physics_interpolation_mode = 0, unique_name_in_owner = false;
	public Var ready = new Signal("ready"), tree_entered = new Signal("tree_entered"), tree_exiting = new Signal("tree_exiting"), tree_exited = new Signal("tree_exited"), child_entered_tree = new Signal("child_entered_tree");
	internal Node up;
	internal readonly List<Node> kids = new List<Node>();
	internal bool inside, wasReady, dead;
	internal bool runProcess = true, runPhysics = true, runInput = true;
	HashSet<string> groups;

	/// <summary>Nodes that exist and nodes inside the running tree.</summary>
	internal static int Alive, Placed_;
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<Node, string> Trace = Environment_Trace();
	static System.Collections.Concurrent.ConcurrentDictionary<Node, string> Environment_Trace() => System.Environment.GetEnvironmentVariable("TIDES_NODES") != null ? new System.Collections.Concurrent.ConcurrentDictionary<Node, string>() : null;
	public Node() { System.Threading.Interlocked.Increment(ref Alive); if (Trace != null) Trace[this] = System.Environment.StackTrace; }
	/// <summary>Part of a loaded model that is only copied; it does not count as a loose node.</summary>
	internal void Template() { System.Threading.Interlocked.Decrement(ref Alive); if (Trace != null) Trace.TryRemove(this, out _); }
	public virtual Var _ready() => default;
	public virtual Var _enter_tree() => default;
	public virtual Var _exit_tree() => default;
	public virtual Var _process(Var dt) => default;
	public virtual Var _physics_process(Var dt) => default;
	public virtual Var _input(Var e) => default;
	public virtual Var _unhandled_input(Var e) => default;

	/// <summary>Called for the engine parts of a node when it joins or leaves the running tree.</summary>
	protected virtual void Joined() { }
	protected virtual void Left() { }
	/// <summary>Called when the parent changed.</summary>
	protected virtual void Moved() { }

	public Var add_child(Var c) => add_child(c, false);
	public Var add_child(Var c, Var readable) => add_child(c, readable, 0);
	public Var add_child(Var c, Var readable, Var mode)
	{
		var n = (Node)c.O_;
		if (n.up != null) { G.Fault("Node already has a parent: " + n.name.Str); return default; }
		n.up = this;
		kids.Add(n);
		if (n.name.Str == "") n.name = "@" + n.GetType().Name + "@" + n.Id;
		n.Moved();
		if (inside) { n.Enter(); n.Ready(); }
		SceneTree.Stale = true;
		return default;
	}
	public Var add_sibling(Var c) => up.add_child(c);
	public Var remove_child(Var c)
	{
		var n = (Node)c.O_;
		if (n.up != this) return default;
		if (n.inside) n.Leave();
		kids.Remove(n);
		n.up = null;
		n.Moved();
		SceneTree.Stale = true;
		return default;
	}
	void Enter()
	{
		inside = true;
		Placed_++;
		Joined();
		_enter_tree();
		((Signal)tree_entered.O_).emit();
		for (int i = 0; i < kids.Count; i++) if (!kids[i].inside) kids[i].Enter();
	}
	void Ready()
	{
		for (int i = 0; i < kids.Count; i++) kids[i].Ready();
		if (wasReady) return;
		wasReady = true;
		_ready();
		((Signal)ready.O_).emit();
	}
	void Leave()
	{
		for (int i = kids.Count - 1; i >= 0; i--) if (i < kids.Count) kids[i].Leave();
		((Signal)tree_exiting.O_).emit();
		_exit_tree();
		Left();
		inside = false;
		Placed_--;
		((Signal)tree_exited.O_).emit();
	}
	internal void Root() { Enter(); Ready(); }
	public Var queue_free() { if (!dead) { dead = true; SceneTree.Doomed.Add(this); } return default; }
	public Var is_queued_for_deletion() => dead;
	public override Var free()
	{
		if (freed) return default;
		up?.remove_child(this);
		Destroy();
		return default;
	}
	void Destroy()
	{
		while (kids.Count > 0) { var k = kids[kids.Count - 1]; if (k.inside) k.Leave(); kids.RemoveAt(kids.Count - 1); k.up = null; k.Destroy(); }
		_notification(NOTIFICATION_PREDELETE);
		Gone();
		freed = true;
		System.Threading.Interlocked.Decrement(ref Alive);
		if (Trace != null) Trace.TryRemove(this, out _);
	}
	/// <summary>Releases what the engine part holds.</summary>
	protected virtual void Gone() { }

	public Var get_parent() => up;
	public Var get_child_count() => kids.Count;
	public Var get_child(Var i) { long k = i.I; if (k < 0) k += kids.Count; if (k < 0 || k >= kids.Count) { G.Fault("No child " + i.I); return default; } return kids[(int)k]; }
	public Var get_children() { var a = new Arr(); foreach (var k in kids) a.Add(k); return a; }
	public Var get_index() => up == null ? 0 : up.kids.IndexOf(this);
	public Var move_child(Var c, Var to) { var n = (Node)c.O_; kids.Remove(n); long i = to.I; if (i < 0) i += kids.Count + 1; kids.Insert((int)Math.Min(i, kids.Count), n); n.Moved(); SceneTree.Stale = true; return default; }
	public Var move_to_front() => up?.move_child(this, -1) ?? default;
	Node Seek(string path)
	{
		Node n = this;
		foreach (var p in path.Split('/'))
		{
			if (n == null) return null;
			if (p == "" || p == ".") continue;
			if (p == "..") { n = n.up; continue; }
			n = n.kids.Find(k => k.name.Str == p);
		}
		return n;
	}
	public Var get_node(Var path) { var n = path.Str.StartsWith("/root") ? ((Node)SceneTree.Now.root.O_).Seek(path.Str.Substring(5)) : Seek(path.Str); if (n == null) G.Fault("No node " + path.Str); return n; }
	public Var get_node_or_null(Var path) => Seek(path.Str);
	public Var has_node(Var path) => Seek(path.Str) != null;
	public Var find_child(Var pattern) => find_child(pattern, true, true);
	public Var find_child(Var pattern, Var deep) => find_child(pattern, deep, true);
	public Var find_child(Var pattern, Var deep, Var owned)
	{
		var p = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(pattern.Str).Replace("\\*", ".*").Replace("\\?", ".") + "$");
		return Find(p, deep.Ok);
	}
	Node Find(System.Text.RegularExpressions.Regex p, bool deep)
	{
		foreach (var k in kids) { if (p.IsMatch(k.name.Str)) return k; if (deep) { var r = k.Find(p, true); if (r != null) return r; } }
		return null;
	}
	public Var find_children(Var pattern) => find_children(pattern, "", true, true);
	public Var find_children(Var pattern, Var type) => find_children(pattern, type, true, true);
	public Var find_children(Var pattern, Var type, Var deep) => find_children(pattern, type, deep, true);
	public Var find_children(Var pattern, Var type, Var deep, Var owned)
	{
		var a = new Arr();
		var p = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(pattern.Str).Replace("\\*", ".*").Replace("\\?", ".") + "$");
		void Go(Node n) { foreach (var k in n.kids) { if (p.IsMatch(k.name.Str) && (type.Str == "" || k.IsA(type.Str))) a.Add(k); if (deep.Ok) Go(k); } }
		Go(this);
		return a;
	}
	internal bool IsA(string type) { for (var t = GetType(); t != null; t = t.BaseType) if (t.Name == type) return true; return false; }
	public Var is_class(Var type) => IsA(type.Str);
	public Var get_path() { var s = ""; for (var n = this; n != null; n = n.up) s = "/" + n.name.Str + s; return s; }
	public Var is_ancestor_of(Var c) { for (var n = ((Node)c.O_).up; n != null; n = n.up) if (n == this) return true; return false; }
	public Var is_inside_tree() => inside;
	public Var is_node_ready() => wasReady;
	public Var get_tree() => inside ? (Var)SceneTree.Now : default;
	public Var get_viewport() { for (var n = this; n != null; n = n.up) if (n is IViewport) return n; return default; }
	public Var get_window() => SceneTree.Now.root;
	public Var set_process(Var v) { runProcess = v.Ok; return default; }
	public Var set_physics_process(Var v) { runPhysics = v.Ok; return default; }
	public Var set_process_input(Var v) { runInput = v.Ok; return default; }
	public Var set_process_unhandled_input(Var v) { runInput = v.Ok; return default; }
	public Var is_processing() => runProcess;
	public Var get_process_delta_time() => SceneTree.Now.delta;
	public Var get_physics_process_delta_time() => 1.0 / Engine.physics_ticks_per_second.R;
	public Var add_to_group(Var g) { groups = groups ?? new HashSet<string>(); groups.Add(g.Str); return default; }
	public Var remove_from_group(Var g) { groups?.Remove(g.Str); return default; }
	public Var is_in_group(Var g) => groups != null && groups.Contains(g.Str);
	public Var create_tween() { var t = new Tween(); t.owner = this; SceneTree.Now.tweens.Add(t); return t; }
	public Var set_owner(Var o) { owner = o; return default; }
	/// <summary>Copy of the node with its children.</summary>
	public virtual Var duplicate() => duplicate(15);
	public virtual Var duplicate(Var flags)
	{
		var n = (Node)Activator.CreateInstance(GetType());
		CopyTo(n);
		foreach (var k in kids) n.add_child(k.duplicate(flags));
		return n;
	}
	protected virtual void CopyTo(Node n) { n.name = name; n.process_mode = process_mode; if (groups != null) n.groups = new HashSet<string>(groups); }

	internal bool Allowed(bool paused)
	{
		var n = this;
		while (n != null && n.process_mode.I == PROCESS_MODE_INHERIT) n = n.up;
		long m = n == null ? PROCESS_MODE_PAUSABLE : n.process_mode.I;
		return m == PROCESS_MODE_ALWAYS || m != PROCESS_MODE_DISABLED && (paused ? m == PROCESS_MODE_WHEN_PAUSED : m != PROCESS_MODE_WHEN_PAUSED);
	}
}

public interface IViewport { }

/// <summary>Runs the scene: frames, timers, tweens, deferred deletion.</summary>
public class SceneTree : Obj
{
	public static SceneTree Now;
	internal static bool Stale = true;
	internal static readonly List<Node> Doomed = new List<Node>();
	/// <summary>Creates the root window; the engine part replaces it.</summary>
	public static Func<Node> MakeRoot = () => new Node();

	public Var root;
	public Var paused = false, current_scene, auto_accept_quit = true, physics_interpolation = false;
	public Var process_frame = new Signal("process_frame"), physics_frame = new Signal("physics_frame"), node_added = new Signal("node_added");
	internal double delta;
	public bool Ended;
	public int Code;
	internal readonly List<Tween> tweens = new List<Tween>();
	readonly List<SceneTreeTimer> timers = new List<SceneTreeTimer>();
	readonly List<Node> order = new List<Node>();
	double physicsLeft;

	public SceneTree()
	{
		Now = this;
		Engine.Loop = this;
		var r = MakeRoot();
		r.name = "root";
		root = r;
	}
	public virtual Var _initialize() => default;
	public virtual Var _process(Var dt) => default;
	public virtual Var _physics_process(Var dt) => default;
	public virtual Var _finalize() => default;

	public void Begin() { _initialize(); ((Node)root.O_).Root(); }

	void Sort()
	{
		Stale = false;
		order.Clear();
		void Go(Node n) { order.Add(n); foreach (var k in n.kids) Go(k); }
		Go((Node)root.O_);
	}
	public IEnumerable<Node> Nodes() { if (Stale) Sort(); return order; }

	static void Safe(Node n, Action a)
	{
		try { a(); }
		catch (Exception e) { Oops(e, n); }
	}
	static readonly HashSet<string> told = new HashSet<string>();
	internal static void Oops(Exception e, Obj n)
	{
		G.Faults++;
		var s = "SCRIPT ERROR: " + n.GetType().Name + ": " + e;
		if (told.Add(s)) G.Err(s);
	}

	/// <summary>One frame.</summary>
	public void Step(double dt)
	{
		delta = dt;
		Engine.Frames++;
		double tick = 1.0 / Engine.physics_ticks_per_second.R;
		physicsLeft += dt * Engine.time_scale.R;
		int most = (int)Engine.max_physics_steps_per_frame.I;
		while (physicsLeft >= tick && most-- > 0 && !Ended)
		{
			physicsLeft -= tick;
			((Signal)physics_frame.O_).emit();
			_physics_process(tick);
			Each(Hook.physics_process, n => n._physics_process(tick));
			Late.Run();
		}
		if (physicsLeft > tick) physicsLeft = 0;
		Engine.Between = Math.Min(1, physicsLeft / tick);
		if (Ended) return;
		((Signal)process_frame.O_).emit();
		_process(dt);
		Each(Hook.process, n => n._process(dt));
		Late.Run();
		for (int i = 0; i < timers.Count; i++)
		{
			var t = timers[i];
			if (paused.Ok && !t.always) continue;
			double left = t.time_left.R - dt;
			t.time_left = left;
			if (left > 0) continue;
			timers.RemoveAt(i--);
			try { ((Signal)t.timeout.O_).emit(); } catch (Exception e) { Oops(e, this); }
		}
		for (int i = 0; i < tweens.Count; i++)
		{
			var t = tweens[i];
			bool on;
			try { on = t.Advance(dt, paused.Ok); } catch (Exception e) { Oops(e, this); on = false; }
			if (!on) { tweens.Remove(t); i--; }
		}
		Late.Run();
		while (Doomed.Count > 0)
		{
			var list = Doomed.ToArray();
			Doomed.Clear();
			foreach (var n in list) n.free();
		}
	}
	void Each(int hook, Action<Node> f)
	{
		if (Stale) Sort();
		bool rest = paused.Ok;
		var list = order.ToArray();
		foreach (var n in list)
		{
			if ((n.hooks & hook) == 0 || n.freed || !n.inside || !(hook == Hook.process ? n.runProcess : n.runPhysics) || !n.Allowed(rest)) continue;
			Safe(n, () => f(n));
		}
	}
	/// <summary>Tells every node about something from outside, such as a lost focus.</summary>
	public void Tell(long what)
	{
		foreach (var n in new List<Node>(Nodes()))
		{
			if (n.freed) continue;
			try { n._notification(what); } catch (Exception x) { Oops(x, n); }
		}
	}
	public void Focus(bool on) => Tell(on ? Node.NOTIFICATION_APPLICATION_FOCUS_IN : Node.NOTIFICATION_APPLICATION_FOCUS_OUT);
	/// <summary>The window wants to close; a game that keeps the decision closes itself after saving.</summary>
	public void Close() { Tell(Node.NOTIFICATION_WM_CLOSE_REQUEST); if (auto_accept_quit.Ok) quit(); }
	public Var quit() => quit(0);
	public Var quit(Var code) { Ended = true; Code = (int)code.I; return default; }
	public Var get_root() => root;
	public Var create_timer(Var time) => create_timer(time, true);
	public Var create_timer(Var time, Var always) => create_timer(time, always, false, false);
	public Var create_timer(Var time, Var always, Var physics) => create_timer(time, always, physics, false);
	public Var create_timer(Var time, Var always, Var physics, Var real) { var t = new SceneTreeTimer { time_left = time.R, always = always.Ok }; timers.Add(t); return t; }
	public Var create_tween() { var t = new Tween(); tweens.Add(t); return t; }
	public Var get_nodes_in_group(Var g) { var a = new Arr(); foreach (var n in Nodes()) if (n.is_in_group(g).Ok) a.Add(n); return a; }
	public Var get_first_node_in_group(Var g) { foreach (var n in Nodes()) if (n.is_in_group(g).Ok) return n; return default; }
	public Var call_group(Var g, Var method) { foreach (var n in new List<Node>(Nodes())) if (n.is_in_group(g).Ok) n.call(method); return default; }
	public Var get_frame() => Engine.Frames;
	public Var get_node_count() { int n = 0; foreach (var _ in Nodes()) n++; return n; }
}

public sealed class SceneTreeTimer : RefCounted
{
	public Var time_left = 0.0;
	public Var timeout = new Signal("timeout");
	internal bool always = true;
}

/// <summary>Timer as a node.</summary>
public class Timer : Node
{
	public Var wait_time = 1.0, one_shot = false, autostart = false, timeout = new Signal("timeout");
	double left = -1;
	public Timer() { hooks |= Hook.process; }
	public override Var _ready() { if (autostart.Ok) start(); return default; }
	public Var start() { left = wait_time.R; return default; }
	public Var start(Var t) { wait_time = t; return start(); }
	public Var stop() { left = -1; return default; }
	public Var is_stopped() => left < 0;
	public Var time_left => Math.Max(0, left);
	public override Var _process(Var dt)
	{
		if (left < 0) return default;
		left -= dt.R;
		if (left > 0) return default;
		left = one_shot.Ok ? -1 : Math.Max(0, left + wait_time.R);
		((Signal)timeout.O_).emit();
		return default;
	}
}

/// <summary>Chain of animated properties.</summary>
public sealed class Tween : RefCounted
{
	public const long TRANS_LINEAR = 0, TRANS_SINE = 1, TRANS_QUINT = 2, TRANS_QUART = 3, TRANS_QUAD = 4, TRANS_EXPO = 5, TRANS_ELASTIC = 6, TRANS_CUBIC = 7, TRANS_CIRC = 8, TRANS_BOUNCE = 9, TRANS_BACK = 10, TRANS_SPRING = 11,
		EASE_IN = 0, EASE_OUT = 1, EASE_IN_OUT = 2, EASE_OUT_IN = 3, TWEEN_PROCESS_PHYSICS = 0, TWEEN_PROCESS_IDLE = 1, TWEEN_PAUSE_BOUND = 0, TWEEN_PAUSE_STOP = 1, TWEEN_PAUSE_PROCESS = 2;
	public Var finished = new Signal("finished"), step_finished = new Signal("step_finished");
	internal Node owner;
	internal long trans, ease = EASE_IN_OUT;
	readonly List<List<Tweener>> steps = new List<List<Tweener>>();
	bool side, allParallel, alive = true, resting;
	int at, loops = 1, done;
	bool begun;
	long rest;
	double speed = 1;

	T Add<T>(T t) where T : Tweener
	{
		t.trans = trans; t.ease = ease;
		if ((side || allParallel) && steps.Count > 0) steps[steps.Count - 1].Add(t);
		else steps.Add(new List<Tweener> { t });
		side = false;
		return t;
	}
	public Var tween_property(Var o, Var path, Var to, Var time) => Add(new PropertyTweener { o = (Obj)o.O_, path = path.Str, to = to, time = time.R });
	public Var tween_interval(Var time) => Add(new IntervalTweener { time = time.R });
	public Var tween_callback(Var f) => Add(new CallbackTweener { f = (Fn)f.O_ });
	public Var tween_method(Var f, Var a, Var b, Var time) => Add(new MethodTweener { f = (Fn)f.O_, start = a, to = b, time = time.R });
	public Var set_trans(Var v) { trans = v.I; return this; }
	public Var set_ease(Var v) { ease = v.I; return this; }
	public Var set_loops() => set_loops(0);
	public Var set_loops(Var n) { loops = (int)n.I; return this; }
	public Var set_parallel() => set_parallel(true);
	public Var set_parallel(Var v) { allParallel = v.Ok; return this; }
	public Var set_pause_mode(Var v) { rest = v.I; return this; }
	public Var set_process_mode(Var v) => this;
	public Var set_speed_scale(Var v) { speed = v.R; return this; }
	public Var bind_node(Var n) { owner = (Node)n.O_; return this; }
	public Var parallel() { side = true; return this; }
	public Var chain() { side = false; allParallel = false; return this; }
	public Var kill() { alive = false; return default; }
	public Var stop() { resting = true; at = 0; begun = false; return default; }
	public Var pause() { resting = true; return default; }
	public Var play() { resting = false; return default; }
	public Var is_valid() => alive;
	public Var is_running() => alive && !resting;

	internal bool Advance(double dt, bool paused)
	{
		if (!alive || owner != null && owner.freed) { alive = false; return false; }
		if (resting || steps.Count == 0) return alive;
		if (paused && this.rest != TWEEN_PAUSE_PROCESS && (this.rest == TWEEN_PAUSE_STOP || owner == null || !owner.Allowed(true))) return true;
		dt *= speed;
		for (int guard = 0; guard < 1000; guard++)
		{
			var s = steps[at];
			if (!begun) { begun = true; foreach (var t in s) t.Begin(); }
			double rest = dt;
			bool busy = false;
			foreach (var t in s) { double r = dt; if (t.Go(ref r)) busy = true; else rest = Math.Min(rest, r); if (!alive) return false; }
			if (busy) return true;
			begun = false;
			((Signal)step_finished.O_).emit(at);
			if (++at >= steps.Count)
			{
				at = 0;
				done++;
				if (loops > 0 && done >= loops) { alive = false; ((Signal)finished.O_).emit(); return false; }
			}
			dt = rest;
			if (dt <= 0) return true;
		}
		return true;
	}

	/// <summary>Curve value for t in 0..1.</summary>
	public static double Curve(long trans, long ease, double t)
	{
		if (t <= 0) return 0;
		if (t >= 1) return 1;
		if (trans == TRANS_LINEAR) return t;
		switch (ease)
		{
			case EASE_IN: return In(trans, t);
			case EASE_OUT: return 1 - In(trans, 1 - t);
			case EASE_IN_OUT: return t < .5 ? In(trans, t * 2) * .5 : 1 - In(trans, 2 - t * 2) * .5;
		}
		return t < .5 ? (1 - In(trans, 1 - t * 2)) * .5 : .5 + In(trans, t * 2 - 1) * .5;
	}
	static double In(long trans, double t)
	{
		switch (trans)
		{
			case TRANS_SINE: return 1 - Math.Cos(t * Math.PI / 2);
			case TRANS_QUINT: return t * t * t * t * t;
			case TRANS_QUART: return t * t * t * t;
			case TRANS_QUAD: return t * t;
			case TRANS_EXPO: return Math.Pow(2, 10 * (t - 1)) - .001;
			case TRANS_ELASTIC: return -Math.Pow(2, 10 * (t - 1)) * Math.Sin((t - 1 - .075) * 2 * Math.PI / .3);
			case TRANS_CUBIC: return t * t * t;
			case TRANS_CIRC: return 1 - Math.Sqrt(1 - t * t);
			case TRANS_BOUNCE: return 1 - Bounce(1 - t);
			case TRANS_BACK: return t * t * (2.70158 * t - 1.70158);
			case TRANS_SPRING: { double s = 1 - t; s = (Math.Sin(s * Math.PI * (.2 + 2.5 * s * s * s)) * Math.Pow(1 - s, 2.2) + s) * (1 + 1.2 * (1 - s)); return 1 - s; }
		}
		return t;
	}
	static double Bounce(double t)
	{
		if (t < 1 / 2.75) return 7.5625 * t * t;
		if (t < 2 / 2.75) { t -= 1.5 / 2.75; return 7.5625 * t * t + .75; }
		if (t < 2.5 / 2.75) { t -= 2.25 / 2.75; return 7.5625 * t * t + .9375; }
		t -= 2.625 / 2.75;
		return 7.5625 * t * t + .984375;
	}
	public static Var Mix(in Var a, in Var b, double t)
	{
		if (a.K_ == Var.INT && b.K_ == Var.INT) return (long)G.Round(a.N_ + (b.N_ - a.N_) * t);
		if (a.IsNum) return a.R + (b.R - a.R) * t;
		if (a.K_ == Var.BASIS || a.K_ == Var.XFORM) return Mats.Blend(a, b, (float)t);
		if (a.K_ == Var.QUAT) return Mats.Slerp(a, b, (float)t);
		if (a.O_ != null || a.K_ < Var.VEC2) return t < 1 ? a : b;
		return Var.F(a.K_, (float)(a.X_ + (b.X_ - a.X_) * t), (float)(a.Y_ + (b.Y_ - a.Y_) * t), (float)(a.Z_ + (b.Z_ - a.Z_) * t), (float)(a.W_ + (b.W_ - a.W_) * t));
	}
}

public abstract class Tweener : RefCounted
{
	internal double time, wait, spent;
	internal long trans, ease;
	internal virtual void Begin() { spent = 0; }
	/// <summary>True while busy; r is the time left over at the end.</summary>
	internal abstract bool Go(ref double r);
	protected bool Clock(ref double r, out double t)
	{
		spent += r;
		double run = spent - wait;
		t = run < 0 ? -1 : time <= 0 ? 1 : Math.Min(1, run / time);
		if (run < time || run < 0) return true;
		r = run - time;
		return false;
	}
	public Var set_trans(Var v) { trans = v.I; return this; }
	public Var set_ease(Var v) { ease = v.I; return this; }
	public Var set_delay(Var v) { wait = v.R; return this; }
}
public sealed class PropertyTweener : Tweener
{
	internal Obj o;
	internal string path;
	internal Var to;
	Var start, goal;
	bool given, relative, taken;
	public Var from(Var v) { start = v; given = true; return this; }
	public Var from_current() { start = Reflect.Path(o, path); given = true; return this; }
	public Var as_relative() { relative = true; return this; }
	internal override void Begin() { base.Begin(); taken = false; }
	internal override bool Go(ref double r)
	{
		if (o == null || o.freed) return false;
		bool busy = Clock(ref r, out double t);
		if (t < 0) return true;
		if (!taken) { taken = true; if (!given) start = Reflect.Path(o, path); goal = relative ? start + to : to; if (start.K_ == Var.FLOAT && goal.K_ == Var.INT) goal = goal.R; }
		Reflect.Set(o, path, t >= 1 ? goal : Tween.Mix(start, goal, Tween.Curve(trans, ease, t)));
		return busy;
	}
}
public sealed class MethodTweener : Tweener
{
	internal Fn f;
	internal Var start, to;
	internal override bool Go(ref double r)
	{
		bool busy = Clock(ref r, out double t);
		if (t < 0) return true;
		f.Call(t >= 1 ? to : Tween.Mix(start, to, Tween.Curve(trans, ease, t)));
		return busy;
	}
}
public sealed class IntervalTweener : Tweener { internal override bool Go(ref double r) => Clock(ref r, out _); }
public sealed class CallbackTweener : Tweener
{
	internal Fn f;
	internal override bool Go(ref double r) { if (Clock(ref r, out _)) return true; f.Call(); return false; }
}
}
