using System;
using System.Collections.Generic;

namespace TidesRuntime
{
// ------------------------------------------------ input
public class InputEvent : Resource
{
	public Var device = 0;
	public Var is_pressed() => this is InputEventKey k ? k.pressed : this is InputEventMouseButton m ? m.pressed : false;
	public Var is_echo() => this is InputEventKey k && k.echo.Ok;
}
public class InputEventWithModifiers : InputEvent
{
	public Var alt_pressed = false, shift_pressed = false, ctrl_pressed = false, meta_pressed = false;
}
public class InputEventKey : InputEventWithModifiers
{
	public Var pressed = false, keycode = 0, physical_keycode = 0, key_label = 0, unicode = 0, echo = false;
	public Var get_keycode_with_modifiers() => keycode;
}
public class InputEventMouse : InputEventWithModifiers
{
	public Var button_mask = 0, position = Vector2.ZERO, global_position = Vector2.ZERO;
}
public class InputEventMouseButton : InputEventMouse
{
	public Var pressed = false, button_index = 0, factor = 1.0, double_click = false, canceled = false;
}
public class InputEventMouseMotion : InputEventMouse
{
	public Var relative = Vector2.ZERO, screen_relative = Vector2.ZERO, velocity = Vector2.ZERO, screen_velocity = Vector2.ZERO, pressure = 0.0;
}

public static class Input
{
	public const long MOUSE_MODE_VISIBLE = 0, MOUSE_MODE_HIDDEN = 1, MOUSE_MODE_CAPTURED = 2, MOUSE_MODE_CONFINED = 3;
	/// <summary>Sets the pointer mode of the window.</summary>
	public static Action<long> Pointer = m => { };
	static long mode;
	static readonly HashSet<long> keys = new HashSet<long>(), places = new HashSet<long>(), buttons = new HashSet<long>();
	static readonly List<InputEvent> queue = new List<InputEvent>();
	public static Var mouse_mode { get => mode; set { mode = value.I; Pointer(mode); } }
	public static Var is_key_pressed(Var k) => keys.Contains(k.I);
	public static Var is_physical_key_pressed(Var k) => places.Contains(k.I);
	public static Var is_mouse_button_pressed(Var b) => buttons.Contains(b.I);
	public static Var get_mouse_button_mask() => (buttons.Contains(1) ? 1 : 0) | (buttons.Contains(2) ? 2 : 0) | (buttons.Contains(3) ? 4 : 0);
	public static Var warp_mouse(Var p) => default;
	/// <summary>Takes an event; it reaches the game at the start of the next frame.</summary>
	public static Var parse_input_event(Var e) { queue.Add((InputEvent)e.O_); return default; }
	public static Var flush_buffered_events() { Flush(); return default; }
	/// <summary>Everything counts as released, for example when the window loses the focus.</summary>
	public static void Release()
	{
		foreach (long k in new List<long>(keys)) queue.Add(new InputEventKey { keycode = k, physical_keycode = k });
		foreach (long b in new List<long>(buttons)) queue.Add(new InputEventMouseButton { button_index = b, position = SceneTree.Now.root.O_ is Viewport v ? v.Mouse : Vector2.ZERO });
	}
	public static void Flush()
	{
		if (queue.Count == 0) return;
		var list = queue.ToArray();
		queue.Clear();
		foreach (var e in list)
		{
			if (e is InputEventKey k)
			{
				if (k.pressed.Ok) { if (k.keycode.I != 0) keys.Add(k.keycode.I); if (k.physical_keycode.I != 0) places.Add(k.physical_keycode.I); }
				else { keys.Remove(k.keycode.I); places.Remove(k.physical_keycode.I); }
			}
			else if (e is InputEventMouseButton m && m.button_index.I < 4) { if (m.pressed.Ok) buttons.Add(m.button_index.I); else buttons.Remove(m.button_index.I); }
			(SceneTree.Now.root.O_ as Viewport)?.Push(e);
		}
	}
}

// ------------------------------------------------ viewports and windows
public class Viewport : Node, IViewport
{
	public const long MSAA_DISABLED = 0, MSAA_2X = 1, MSAA_4X = 2, MSAA_8X = 3, SCALING_3D_MODE_BILINEAR = 0, SCALING_3D_MODE_FSR = 1, SCREEN_SPACE_AA_DISABLED = 0, SCREEN_SPACE_AA_FXAA = 1;
	public Var msaa_3d = 0, screen_space_aa = 0, scaling_3d_mode = 0, scaling_3d_scale = 1.0, use_occlusion_culling = false, use_debanding = false, use_taa = false, positional_shadow_atlas_size = 2048, transparent_bg = false, own_world_3d = false, gui_disable_input = false, mesh_lod_threshold = 1.0, disable_3d = false, handle_input_locally = true, use_hdr_2d = false, canvas_item_default_texture_filter = 1;
	internal Camera3D Eye;
	internal Control Focus, Over;
	Control held;
	internal Var Mouse = Vector2.ZERO;
	bool handled, showFocus;
	World3D world;
	ViewportTexture picture;
	internal object body;
	/// <summary>Size in units of the flat elements, and in pixels.</summary>
	internal virtual F2 VisibleSize => PixelSize;
	internal virtual F2 PixelSize => new F2(1440, 810);
	internal float Stretch => PixelSize.x / Math.Max(1, VisibleSize.x);

	internal Var OwnWorld()
	{
		if (world == null && !own_world_3d.Ok) for (Node n = up; n != null; n = n.up) if (n is Viewport v) return v.OwnWorld();
		return world ?? (world = new World3D());
	}
	public Var world_3d { get => OwnWorld(); set { world = value.O_ as World3D; } }
	public Var find_world_3d() => OwnWorld();
	public Var get_camera_3d() => Eye;
	public Var get_visible_rect() { var s = VisibleSize; return Var.F(Var.RECT2, 0, 0, s.x, s.y); }
	public Var get_mouse_position() => Mouse;
	public Var get_texture() => picture ?? (picture = new ViewportTexture { of = this });
	public Var get_viewport_rid() => this;
	public Var set_input_as_handled() { handled = true; return default; }
	public Var is_input_handled() => handled;
	public Var gui_get_focus_owner() => Focus;
	public Var gui_release_focus() { Take(null); return default; }
	public Var gui_get_hovered_control() => Over;
	public Var warp_mouse(Var p) { Mouse = p; return default; }
	protected override void Gone() { Stage.At.ViewportGone(this); }

	internal void Take(Control c)
	{
		if (Focus == c) return;
		var old = Focus;
		Focus = c;
		if (old != null) { old.dirty = true; ((Signal)old.focus_exited.O_).emit(); }
		if (c != null && Focus == c) { c.dirty = true; ((Signal)c.focus_entered.O_).emit(); }
	}
	internal void Forget(Control c) { if (Over == c) Over = null; if (held == c) held = null; }

	/// <summary>Flat elements in the order they are drawn.</summary>
	internal List<CanvasItem> Order()
	{
		var layers = new List<(long, int, Node)> { (0, 0, this) };
		var r = new List<CanvasItem>();
		void Seek(Node n) { foreach (var k in n.kids) { if (k is Viewport) continue; if (k is CanvasLayer l) { if (!l.visible.Ok) continue; layers.Add((l.layer.I, layers.Count, l)); } if (!(k is CanvasItem c) || c.Shown) Seek(k); } }
		Seek(this);
		layers.Sort((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : a.Item2.CompareTo(b.Item2));
		void Go(Node n) { foreach (var k in n.kids) { if (k is Viewport || k is CanvasLayer) continue; if (k is CanvasItem c) { if (!c.Shown) continue; r.Add(c); } Go(k); } }
		foreach (var l in layers) Go(l.Item3);
		return r;
	}
	Control Under(F2 p)
	{
		var all = Order();
		for (int i = all.Count - 1; i >= 0; i--)
			if (all[i] is Control c && c.mouse_filter.I != Control.MOUSE_FILTER_IGNORE)
			{
				var q = Local(c, p);
				if (c._has_point(Var.V2(q.x, q.y)).Ok) return c;
			}
		return null;
	}
	static F2 Local(Control c, F2 p) { c.Whole(out var a, out var g); return new F2((p.x - a.x) / g.x, (p.y - a.y) / g.y); }
	void Point(Control c)
	{
		if (c == Over) return;
		var old = Over;
		Over = c;
		if (old != null && old.inside) { old.dirty = true; ((Signal)old.mouse_exited.O_).emit(); }
		if (c != null && Over == c) { c.dirty = true; ((Signal)c.mouse_entered.O_).emit(); }
		Hovering = 0;
	}
	/// <summary>Seconds the pointer rests on the same element.</summary>
	internal double Hovering;
	internal void Rest(double dt)
	{
		Hovering += dt;
		if (Over != null && (!Over.inside || !Over.is_visible_in_tree().Ok)) Point(null);
		if (Focus != null && (Focus.freed || !Focus.is_visible_in_tree().Ok)) Take(null);
	}

	public Var push_input(Var e) => push_input(e, false);
	public Var push_input(Var e, Var local) { Push((InputEvent)e.O_); return default; }
	/// <summary>Sends an event through the tree: first nodes, then the flat elements, then what is left.</summary>
	internal void Push(InputEvent e)
	{
		handled = false;
		if (e is InputEventMouse any) Mouse = any.position;
		var nodes = new List<Node>(SceneTree.Now.Nodes());
		for (int i = nodes.Count - 1; i >= 0 && !handled; i--)
		{
			var n = nodes[i];
			if ((n.hooks & Hook.input) == 0 || n.freed || !n.inside || !n.runInput || !n.Allowed(SceneTree.Now.paused.Ok)) continue;
			try { n._input(e); } catch (Exception x) { SceneTree.Oops(x, n); }
		}
		if (handled) { if (e is InputEventMouseMotion) Point(Input.mouse_mode.I == Input.MOUSE_MODE_CAPTURED ? null : Under(Mouse.P2)); return; }
		if (e is InputEventMouse m) Mousing(m); else if (e is InputEventKey k) Typing(k);
		if (handled) return;
		for (int i = nodes.Count - 1; i >= 0 && !handled; i--)
		{
			var n = nodes[i];
			if ((n.hooks & Hook.unhandled_input) == 0 || n.freed || !n.inside || !n.Allowed(SceneTree.Now.paused.Ok)) continue;
			try { n._unhandled_input(e); } catch (Exception x) { SceneTree.Oops(x, n); }
		}
	}
	void Tell(Control c, InputEvent e)
	{
		for (; c != null; c = c.mouse_filter.I == Control.MOUSE_FILTER_PASS && e is InputEventMouse ? c.up as Control : null)
		{
			F2 p = Local(c, Mouse.P2);
			var give = e;
			if (e is InputEventMouse m) { give = (InputEvent)Copy(m); var q = (InputEventMouse)give; q.position = Var.V2(p.x, p.y); if (give is InputEventMouseMotion o) { c.Whole(out _, out var g); o.relative = Var.V2(o.relative.X_ / g.x, o.relative.Y_ / g.y); } }
			try
			{
				((Signal)c.gui_input.O_).emit(give);
				if (handled) return;
				if ((c.hooks & Hook.gui_input) != 0) c._gui_input(give);
				if (handled) return;
				c.Feel(give, p);
				if (handled) return;
			}
			catch (Exception x) { SceneTree.Oops(x, c); }
			if (e is InputEventMouse && c.mouse_filter.I == Control.MOUSE_FILTER_STOP) handled = true;
			if (handled) return;
		}
	}
	static object Copy(InputEventMouse m) => m.duplicate().O_;
	void Mousing(InputEventMouse e)
	{
		bool caught = Input.mouse_mode.I == Input.MOUSE_MODE_CAPTURED;
		if (e is InputEventMouseMotion)
		{
			var c = caught ? null : Under(Mouse.P2);
			Point(held ?? c);
			if (held != null) { Tell(held, e); handled = true; } else if (c != null) Tell(c, e);
			return;
		}
		var b = (InputEventMouseButton)e;
		bool wheel = b.button_index.I >= 4;
		if (b.pressed.Ok)
		{
			var c = caught ? null : Under(Mouse.P2);
			if (c == null) { if (!wheel) Take(null); return; }
			if (!wheel)
			{
				if (held == null) held = c;
				if (c.focus_mode.I != Control.FOCUS_NONE) Take(c); else if (b.button_index.I == 1) Take(null);
			}
			Tell(c, e);
			return;
		}
		if (wheel) return;
		var h = held;
		held = null;
		if (h == null) return;
		if (h.inside) Tell(h, e);
		handled = true;
		Point(caught ? null : Under(Mouse.P2));
	}
	void Typing(InputEventKey e)
	{
		if (Focus != null) { Tell(Focus, e); if (handled || Focus == null) return; }
		if (!e.pressed.Ok || Focus == null && e.keycode.I != K.KEY_TAB) return;
		long k = e.keycode.I;
		var all = new List<Control>();
		foreach (var c in Order()) if (c is Control d && d.focus_mode.I == Control.FOCUS_ALL && !(d is BaseButton b && b.disabled.Ok)) all.Add(d);
		if (all.Count == 0) return;
		if (k == K.KEY_TAB)
		{
			int i = all.IndexOf(Focus), n = all.Count;
			Take(all[Focus == null ? 0 : (i + (e.shift_pressed.Ok ? n - 1 : 1)) % n]);
			handled = true;
			return;
		}
		F2 way = k == K.KEY_LEFT ? new F2(-1, 0) : k == K.KEY_RIGHT ? new F2(1, 0) : k == K.KEY_UP ? new F2(0, -1) : k == K.KEY_DOWN ? new F2(0, 1) : default;
		if (way.x == 0 && way.y == 0) return;
		F2 Mid(Control c) { var r = c.get_global_rect(); return new F2(r.X_ + r.Z_ / 2, r.Y_ + r.W_ / 2); }
		F2 from = Mid(Focus);
		Control best = null;
		float least = 1e9f;
		foreach (var c in all)
		{
			if (c == Focus) continue;
			F2 q = Mid(c);
			float x = q.x - from.x, y = q.y - from.y, ahead = x * way.x + y * way.y, side = Math.Abs(x * way.y) + Math.Abs(y * way.x);
			if (ahead < 4) continue;
			float cost = ahead + side * 2.5f;
			if (cost < least) { least = cost; best = c; }
		}
		if (best != null) { Take(best); handled = true; }
	}
	/// <summary>Redraws what changed.</summary>
	internal List<CanvasItem> Paint()
	{
		var all = Order();
		foreach (var c in all) if (c is Control d) d.Fit();
		float s = Stretch;
		int round = Atlas.Round;
		foreach (var c in all) c.Refresh(s);
		if (round != Atlas.Round) foreach (var c in all) c.Refresh(s);
		return all;
	}
}

/// <summary>The game window. Flat elements are laid out for 1440 x 810 and grow with the window.</summary>
public class Window : Viewport
{
	public const long MODE_WINDOWED = 0, MODE_MINIMIZED = 1, MODE_MAXIMIZED = 2, MODE_FULLSCREEN = 3, MODE_EXCLUSIVE_FULLSCREEN = 4;
	F2 pixels = new F2(1440, 810);
	public Var size_changed = new Signal("size_changed"), min_size = Vector2i.ZERO, content_scale_factor = 1.0, focus_entered = new Signal("focus_entered"), focus_exited = new Signal("focus_exited"), close_requested = new Signal("close_requested");
	string head = "Tides of Fortune";
	public Var title { get => head; set => head = value.Str; }
	internal override F2 PixelSize => pixels;
	internal override F2 VisibleSize { get { float s = Math.Min(pixels.x / 1440, pixels.y / 810); return s <= 0 ? new F2(1440, 810) : new F2(MathF.Ceiling(pixels.x / s - .001f), MathF.Ceiling(pixels.y / s - .001f)); } }
	public Var size { get => Var.V2i((long)pixels.x, (long)pixels.y); set => DisplayServer.window_set_size(value); }
	/// <summary>Told by the host when the window has a new size.</summary>
	public void Resize(int w, int h)
	{
		if (w < 1 || h < 1 || w == (int)pixels.x && h == (int)pixels.y) return;
		pixels = new F2(w, h);
		foreach (var n in new List<Node>(SceneTree.Now.Nodes())) if (n is Control c && !c.freed) c.Fit();
		((Signal)size_changed.O_).emit();
	}
	public Var move_to_center() { DisplayServer.At.Center(); return default; }
	public Var has_window_focus() => true;
}

public class SubViewport : Viewport
{
	public const long UPDATE_DISABLED = 0, UPDATE_ONCE = 1, UPDATE_WHEN_VISIBLE = 2, UPDATE_WHEN_PARENT_VISIBLE = 3, UPDATE_ALWAYS = 4, CLEAR_MODE_ALWAYS = 0, CLEAR_MODE_NEVER = 1;
	internal static readonly List<SubViewport> All = new List<SubViewport>();
	protected override void Joined() { base.Joined(); All.Add(this); }
	protected override void Left() { All.Remove(this); base.Left(); }
	Var big = Var.V2i(512, 512);
	public Var render_target_update_mode = UPDATE_WHEN_VISIBLE, render_target_clear_mode = CLEAR_MODE_ALWAYS, size_2d_override = Vector2i.ZERO, size_2d_override_stretch = false;
	public Var size { get => big; set => big = Var.V2i(Math.Max(2, (long)value.X_), Math.Max(2, (long)value.Y_)); }
	internal override F2 PixelSize => big.P2;
}

/// <summary>Screens and window; the host provides the real ones.</summary>
public class Display
{
	protected long mode, screen;
	protected Var size = Var.V2i(1440, 810), at = Var.V2i(0, 0);
	protected bool bare;
	public virtual string Name => "headless";
	public virtual int Screens => 1;
	public virtual int Primary => 0;
	public virtual int Current => (int)screen;
	public virtual Var ScreenSize(int i) => Var.V2i(1920, 1080);
	public virtual Var Usable(int i) => Var.F(Var.RECT2I, 0, 0, 1920, 1032);
	public virtual long Mode => mode;
	public virtual Var Size => size;
	public virtual Var At => at;
	public virtual bool Bare => bare;
	public virtual void SetMode(long m) { mode = m; if (m >= 3) Told(ScreenSize(Current)); else Told(size); }
	public virtual void SetSize(Var s) { size = s; if (mode < 3) Told(s); }
	public virtual void SetScreen(int i) { screen = i; }
	public virtual void SetBare(bool on) { bare = on; }
	public virtual void SetSync(bool on) { }
	public virtual void Center() { }
	protected void Told(Var s) { (SceneTree.Now?.root.O_ as Window)?.Resize((int)s.X_, (int)s.Y_); }
}
public static class DisplayServer
{
	public const long VSYNC_DISABLED = 0, VSYNC_ENABLED = 1, VSYNC_ADAPTIVE = 2, VSYNC_MAILBOX = 3, WINDOW_MODE_WINDOWED = 0, WINDOW_MODE_MINIMIZED = 1, WINDOW_MODE_MAXIMIZED = 2, WINDOW_MODE_FULLSCREEN = 3, WINDOW_MODE_EXCLUSIVE_FULLSCREEN = 4, WINDOW_FLAG_RESIZE_DISABLED = 0, WINDOW_FLAG_BORDERLESS = 1;
	public static Display At = new Display();
	public static Var get_name() => At.Name;
	public static Var get_screen_count() => At.Screens;
	public static Var get_primary_screen() => At.Primary;
	public static Var window_get_current_screen() => At.Current;
	public static Var screen_get_size() => At.ScreenSize(At.Current);
	public static Var screen_get_size(Var i) => At.ScreenSize((int)i.I);
	public static Var screen_get_usable_rect() => At.Usable(At.Current);
	public static Var screen_get_usable_rect(Var i) => At.Usable((int)i.I);
	public static Var screen_get_refresh_rate() => 60.0;
	public static Var window_get_mode() => At.Mode;
	public static Var window_set_mode(Var m) { At.SetMode(m.I); return default; }
	public static Var window_get_size() => At.Size;
	public static Var window_set_size(Var s) { At.SetSize(s); return default; }
	public static Var window_get_position() => At.At;
	public static Var window_get_flag(Var f) => f.I == WINDOW_FLAG_BORDERLESS && (At.Bare || At.Mode >= 3);
	public static Var window_set_flag(Var f, Var on) { if (f.I == WINDOW_FLAG_BORDERLESS) At.SetBare(on.Ok); return default; }
	public static Var window_set_current_screen(Var i) { At.SetScreen((int)i.I); return default; }
	public static Var window_set_vsync_mode(Var m) { At.SetSync(m.I != 0); return default; }
	public static Var window_is_focused() => true;
	public static Var window_set_title(Var t) => default;
	public static Var clipboard_get() => LineEdit.Paste();
	public static Var clipboard_set(Var s) { LineEdit.Copy(s.Str); return default; }
	public static Var tts_is_speaking() => false;
}

/// <summary>Flat geometry.</summary>
public static class Geometry2D
{
	static float Cross(F2 a, F2 b, F2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
	/// <summary>Cuts ears off a simple polygon; null when it crosses itself.</summary>
	internal static List<int> Triangles(F2[] p, int n)
	{
		if (n < 3) return null;
		float area = 0;
		for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.x * b.y - a.y * b.x; }
		if (Math.Abs(area) < 1e-9f) return null;
		float sign = area > 0 ? 1 : -1;
		var left = new List<int>(n);
		for (int i = 0; i < n; i++) left.Add(i);
		var r = new List<int>((n - 2) * 3);
		int guard = n * n + 8;
		for (int i = 0; left.Count > 3 && guard-- > 0;)
		{
			int m = left.Count, x = left[(i + m - 1) % m], y = left[i % m], z = left[(i + 1) % m];
			float c = Cross(p[x], p[y], p[z]) * sign;
			bool ear = c > 0;
			if (Math.Abs(c) < 1e-9f) { left.RemoveAt(i % m); continue; }
			for (int k = 0; k < m && ear; k++)
			{
				int q = left[k];
				if (q == x || q == y || q == z) continue;
				if (Same(p[q], p[x]) || Same(p[q], p[y]) || Same(p[q], p[z])) continue;
				if (Cross(p[x], p[y], p[q]) * sign >= 0 && Cross(p[y], p[z], p[q]) * sign >= 0 && Cross(p[z], p[x], p[q]) * sign >= 0) ear = false;
			}
			if (ear) { r.Add(x); r.Add(y); r.Add(z); left.RemoveAt(i % m); }
			else i = (i + 1) % m;
		}
		if (left.Count != 3) return null;
		r.Add(left[0]); r.Add(left[1]); r.Add(left[2]);
		return r;
	}
	static bool Same(F2 a, F2 b) => Math.Abs(a.x - b.x) < 1e-6f && Math.Abs(a.y - b.y) < 1e-6f;
	static F2[] Read(in Var v) { var s = v.List; var r = new F2[s.Count]; for (int i = 0; i < r.Length; i++) r[i] = s.At(i).P2; return r; }
	public static Var triangulate_polygon(Var v) { var p = Read(v); var t = Triangles(p, p.Length); var l = new ListI(); if (t != null) foreach (int i in t) l.Add(i); return l; }
	/// <summary>Common part of a polygon and a convex polygon.</summary>
	public static Var intersect_polygons(Var a, Var b)
	{
		var p = new List<F2>(Read(a));
		var c = Read(b);
		float area = 0;
		for (int i = 0; i < c.Length; i++) { var u = c[i]; var w = c[(i + 1) % c.Length]; area += u.x * w.y - u.y * w.x; }
		float sign = area > 0 ? 1 : -1;
		for (int i = 0; i < c.Length && p.Count > 0; i++)
		{
			F2 u = c[i], w = c[(i + 1) % c.Length];
			var q = new List<F2>();
			for (int k = 0; k < p.Count; k++)
			{
				F2 s = p[k], e = p[(k + 1) % p.Count];
				float ds = Cross(u, w, s) * sign, de = Cross(u, w, e) * sign;
				if (ds >= 0) q.Add(s);
				if (ds >= 0 != de >= 0) { float t = ds / (ds - de); q.Add(new F2(s.x + (e.x - s.x) * t, s.y + (e.y - s.y) * t)); }
			}
			p = q;
		}
		var r = new Arr();
		if (p.Count < 3) return r;
		var l = new List2();
		foreach (var q in p) if (l.Count == 0 || !Same(q, l.a[l.Count - 1])) l.Add(Var.V2(q.x, q.y));
		if (l.Count > 2) r.Add(l);
		return r;
	}
	public static Var get_closest_point_to_segment(Var p, Var a, Var b)
	{
		float x = b.X_ - a.X_, y = b.Y_ - a.Y_, l = x * x + y * y;
		if (l < 1e-20f) return a;
		float t = Math.Max(0, Math.Min(1, ((p.X_ - a.X_) * x + (p.Y_ - a.Y_) * y) / l));
		return Var.V2(a.X_ + x * t, a.Y_ + y * t);
	}
	public static Var is_point_in_polygon(Var p, Var poly)
	{
		var q = Read(poly);
		bool r = false;
		for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) if (q[i].y > p.Y_ != q[j].y > p.Y_ && p.X_ < (q[j].x - q[i].x) * (p.Y_ - q[i].y) / (q[j].y - q[i].y) + q[i].x) r = !r;
		return r;
	}
}
}
