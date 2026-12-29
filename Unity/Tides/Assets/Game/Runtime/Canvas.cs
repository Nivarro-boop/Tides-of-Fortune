using System;
using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>Triangles of one drawn element: place, colour and picture position per corner.</summary>
public sealed class Pen
{
	public struct Corner { public float x, y, u, v; public uint tint; }
	public Corner[] V = new Corner[256];
	public int[] T = new int[384];
	public int Vn, Tn;
	/// <summary>Physical pixels per unit and the physical place of the element's origin.</summary>
	internal float scale = 1, ox, oy;
	float mx, my, turn, sx = 1, sy = 1, co = 1, si;
	bool moved;
	const float U = 2f / Atlas.Size;

	internal void Clear() { Vn = Tn = 0; Still(); }
	void Still() { moved = false; mx = my = 0; turn = 0; sx = sy = 1; co = 1; si = 0; }
	internal void Move(F2 at, float angle, F2 size)
	{
		mx = at.x; my = at.y; turn = angle; sx = size.x; sy = size.y; co = MathF.Cos(angle); si = MathF.Sin(angle);
		moved = mx != 0 || my != 0 || angle != 0 || sx != 1 || sy != 1;
	}
	static uint Pack(in Var c, float a)
	{
		uint B(float f) => (uint)(Math.Max(0, Math.Min(1, f)) * 255 + .5f);
		return B(c.X_) | B(c.Y_) << 8 | B(c.Z_) << 16 | B(c.W_ * a) << 24;
	}
	void Room(int v, int t)
	{
		if (Vn + v > V.Length) Array.Resize(ref V, Math.Max(V.Length * 2, Vn + v));
		if (Tn + t > T.Length) Array.Resize(ref T, Math.Max(T.Length * 2, Tn + t));
	}
	int P(float x, float y, uint c, float u = U, float v = U)
	{
		if (moved) { float a = x * sx, b = y * sy; x = mx + a * co - b * si; y = my + a * si + b * co; }
		V[Vn] = new Corner { x = x, y = y, u = u, v = v, tint = c };
		return Vn++;
	}
	void Tri(int a, int b, int c) { T[Tn++] = a; T[Tn++] = b; T[Tn++] = c; }

	/// <summary>Filled outline, any simple polygon.</summary>
	internal void Fill(F2[] p, int n, in Var color)
	{
		if (n < 3) return;
		uint c = Pack(color, 1);
		bool round = true;
		float sign = 0;
		for (int i = 0; i < n && round; i++)
		{
			F2 a = p[i], b = p[(i + 1) % n], d = p[(i + 2) % n];
			float k = (b.x - a.x) * (d.y - b.y) - (b.y - a.y) * (d.x - b.x);
			if (Math.Abs(k) < 1e-7f) continue;
			if (sign == 0) sign = k; else if (sign * k < 0) round = false;
		}
		if (round)
		{
			Room(n, n * 3);
			int k = Vn;
			for (int i = 0; i < n; i++) P(p[i].x, p[i].y, c);
			for (int i = 2; i < n; i++) Tri(k, k + i - 1, k + i);
			return;
		}
		var t = Geometry2D.Triangles(p, n);
		if (t == null) return;
		Room(n, t.Count);
		int s = Vn;
		for (int i = 0; i < n; i++) P(p[i].x, p[i].y, c);
		for (int i = 0; i + 2 < t.Count; i += 3) Tri(s + t[i], s + t[i + 1], s + t[i + 2]);
	}
	internal void Box(float x, float y, float w, float h, in Var color)
	{
		uint c = Pack(color, 1);
		Room(4, 6);
		int k = P(x, y, c); P(x + w, y, c); P(x + w, y + h, c); P(x, y + h, c);
		Tri(k, k + 1, k + 2); Tri(k, k + 2, k + 3);
	}
	internal void Circle(float x, float y, float r, in Var color, bool soft)
	{
		uint c = Pack(color, 1), z = Pack(color, 0);
		int n = Math.Max(12, Math.Min(96, (int)(MathF.Sqrt(r * scale) * 7)));
		float f = soft ? .5f / scale : 0;
		Room(1 + n * 2, n * 9);
		int m = P(x, y, c);
		for (int i = 0; i < n; i++)
		{
			float a = i * MathF.PI * 2 / n, s = MathF.Sin(a), q = MathF.Cos(a);
			P(x + q * (r - f), y + s * (r - f), c);
			P(x + q * (r + f), y + s * (r + f), z);
		}
		for (int i = 0; i < n; i++)
		{
			int a = m + 1 + i * 2, b = m + 1 + (i + 1) % n * 2;
			Tri(m, a, b);
			if (soft) { Tri(a, a + 1, b + 1); Tri(a, b + 1, b); }
		}
	}
	/// <summary>Line through all points with joined corners; soft edges fade over one pixel.</summary>
	internal void Line(F2[] p, int n, in Var color, float width, bool soft)
	{
		if (n < 2) return;
		uint c = Pack(color, 1), z = Pack(color, 0);
		bool loop = n > 2 && Math.Abs(p[0].x - p[n - 1].x) < 1e-4f && Math.Abs(p[0].y - p[n - 1].y) < 1e-4f;
		if (loop) n--;
		// Thin lines keep one pixel of width and get lighter instead.
		float pixel = 1 / scale, half = Math.Max(width <= 0 ? pixel : width, soft ? 0 : pixel) * .5f, rim = soft ? pixel * .5f : 0;
		if (soft && half < rim) { float k = half / rim; c = Pack(color, k); half = rim; }
		float inner = half - rim, outer = half + rim;
		Room(n * 4 + 8, (n + 2) * 18);
		int first = Vn;
		F2 Dir(int i, int j)
		{
			float x = p[j].x - p[i].x, y = p[j].y - p[i].y, l = MathF.Sqrt(x * x + y * y);
			return l > 1e-6f ? new F2(x / l, y / l) : new F2(0, 0);
		}
		for (int i = 0; i < n; i++)
		{
			F2 a = i > 0 ? Dir(i - 1, i) : loop ? Dir(n - 1, 0) : default, b = i < n - 1 ? Dir(i, i + 1) : loop ? Dir(n - 1, 0) : default;
			if (a.x == 0 && a.y == 0) a = b;
			if (b.x == 0 && b.y == 0) b = a;
			float nx = -(a.y + b.y), ny = a.x + b.x, l = MathF.Sqrt(nx * nx + ny * ny);
			if (l < 1e-4f) { nx = -b.y; ny = b.x; l = 1; }
			nx /= l; ny /= l;
			float cut = Math.Max(.35f, nx * -b.y + ny * b.x);
			nx /= cut; ny /= cut;
			float px = p[i].x, py = p[i].y;
			if (!loop && soft) { if (i == 0) { px -= b.x * rim; py -= b.y * rim; } else if (i == n - 1) { px += a.x * rim; py += a.y * rim; } }
			P(px + nx * outer, py + ny * outer, z); P(px + nx * inner, py + ny * inner, c); P(px - nx * inner, py - ny * inner, c); P(px - nx * outer, py - ny * outer, z);
		}
		for (int i = 0, m = loop ? n : n - 1; i < m; i++)
		{
			int a = first + i * 4, b = first + (i + 1) % n * 4;
			for (int k = 0; k < 3; k++) { if (!soft && k != 1) continue; Tri(a + k, b + k, b + k + 1); Tri(a + k, b + k + 1, a + k + 1); }
		}
	}
	/// <summary>One line of text with its baseline at x, y.</summary>
	internal float Text(Font font, string s, float x, float y, float size, in Var color, int border = 0)
	{
		var f = font.Face;
		uint c = Pack(color, 1);
		float extra = font.Extra, grow = scale * Math.Abs(sy), back = 1 / grow;
		int q = Math.Max(4, (int)MathF.Round(size * grow * 4)), last = 0;
		bool flat = turn == 0;
		Room(s.Length * 4, s.Length * 6);
		for (int i = 0; i < s.Length; i++)
		{
			int g = f.Glyph(Letters.Code(s, ref i));
			x += f.Pair(last, g) * size;
			last = g;
			// Letters sit on whole physical pixels vertically and on quarters horizontally.
			float px = flat ? ox + (moved ? mx + x * sx : x) * scale : x * grow, py = flat ? oy + (moved ? my + y * sy : y) * scale : y * grow;
			float bx = MathF.Floor(px), by = flat ? MathF.Round(py) : py;
			int part = (int)((px - bx) * 4);
			var k = Atlas.Of(f, g, q, part, border);
			if (k.any)
			{
				float x0 = x + (bx - px + k.left) * back, y0 = y + (by - py - k.top) * back, x1 = x0 + k.w * back, y1 = y0 + k.h * back;
				int v = P(x0, y0, c, k.u0, k.v0); P(x1, y0, c, k.u1, k.v0); P(x1, y1, c, k.u1, k.v1); P(x0, y1, c, k.u0, k.v1);
				Tri(v, v + 1, v + 2); Tri(v, v + 2, v + 3);
			}
			x += f.Advance(g) * size + extra;
		}
		return x;
	}
}

/// <summary>Node drawn in the flat layer above the world.</summary>
public class CanvasItem : Node
{
	bool shown = true;
	Var tint = Color.WHITE, own = Color.WHITE, skin;
	internal readonly Pen pen = new Pen();
	internal bool dirty = true;
	internal int Drawn, round = -1;
	internal object body;
	public Var visibility_changed = new Signal("visibility_changed"), draw = new Signal("draw"), z_index = 0, show_behind_parent = false, texture_filter = 0, light_mask = 1, top_level = false;
	public Var visible { get => shown; set { if (value.Ok == shown) return; shown = value.Ok; dirty = true; ((Signal)visibility_changed.O_).emit(); } }
	public Var modulate { get => tint; set => tint = value; }
	public Var self_modulate { get => own; set => own = value; }
	public Var material { get => skin; set => skin = value; }
	internal bool Shown => shown;
	/// <summary>Smallest frame of all clipping elements around this one, in pixels.</summary>
	internal float[] Clip(float s)
	{
		float[] r = null;
		for (Node n = this; n is CanvasItem; n = n.up)
			if (n is Control c && c.clip_contents.Ok)
			{
				c.Whole(out var a, out var g);
				Var z = c.size;
				float x0 = a.x * s, y0 = a.y * s, x1 = (a.x + z.X_ * g.x) * s, y1 = (a.y + z.Y_ * g.y) * s;
				r = r == null ? new[] { x0, y0, x1, y1 } : new[] { Math.Max(r[0], x0), Math.Max(r[1], y0), Math.Min(r[2], x1), Math.Min(r[3], y1) };
			}
		return r;
	}
	/// <summary>Own tint times that of all parents.</summary>
	internal float[] Tint()
	{
		var r = new[] { own.X_ * tint.X_, own.Y_ * tint.Y_, own.Z_ * tint.Z_, own.W_ * tint.W_ };
		for (Node n = up; n is CanvasItem c; n = n.up) { r[0] *= c.tint.X_; r[1] *= c.tint.Y_; r[2] *= c.tint.Z_; r[3] *= c.tint.W_; }
		return r;
	}
	public virtual Var _draw() => default;
	public Var show() { visible = true; return default; }
	public Var hide() { visible = false; return default; }
	public Var queue_redraw() { dirty = true; return default; }
	public Var is_visible_in_tree()
	{
		if (!inside) return false;
		for (Node n = this; n != null; n = n.up)
		{
			if (n is CanvasItem c && !c.shown) return false;
			if (n is CanvasLayer l && !l.visible.Ok) return false;
		}
		return true;
	}
	internal Viewport View() { for (Node n = up; n != null; n = n.up) if (n is Viewport v) return v; return null; }
	public Var get_viewport_rect() { var v = View(); var s = v == null ? new F2(1440, 810) : v.VisibleSize; return Var.F(Var.RECT2, 0, 0, s.x, s.y); }
	/// <summary>Place and size against the parent.</summary>
	internal virtual void Place(out F2 at, out F2 grow) { at = default; grow = new F2(1, 1); }
	internal void Whole(out F2 at, out F2 grow)
	{
		Place(out at, out grow);
		if (up is CanvasItem p) { p.Whole(out var a, out var g); at = new F2(a.x + at.x * g.x, a.y + at.y * g.y); grow = new F2(grow.x * g.x, grow.y * g.y); }
	}
	public Var get_local_mouse_position() { Whole(out var a, out var g); var v = View(); Var m = v == null ? Vector2.ZERO : v.get_mouse_position(); return Var.V2((m.X_ - a.x) / g.x, (m.Y_ - a.y) / g.y); }
	public Var get_global_mouse_position() { var v = View(); return v == null ? Vector2.ZERO : v.get_mouse_position(); }

	/// <summary>Calls the drawing function when something changed.</summary>
	internal bool Refresh(float stretch)
	{
		Whole(out var a, out var g);
		float s = stretch * g.y;
		bool other = Math.Abs(s - pen.scale) > 1e-4f || round != Atlas.Round;
		if (!dirty && !other) return false;
		dirty = false;
		pen.scale = s; pen.ox = a.x * stretch; pen.oy = a.y * stretch;
		for (int again = 0; again < 2; again++)
		{
			round = Atlas.Round;
			pen.Clear();
			try { Own(); _draw(); } catch (Exception e) { SceneTree.Oops(e, this); }
			if (round == Atlas.Round) break;
		}
		Drawn++;
		return true;
	}
	/// <summary>Drawing of the built-in elements.</summary>
	internal virtual void Own() { }

	static F2[] Points(in Var v, out int n) { if (v.O_ is List2 l) { n = l.Count; return l.a; } var s = v.List; n = s.Count; var r = new F2[n]; for (int i = 0; i < n; i++) r[i] = s.At(i).P2; return r; }
	[ThreadStatic] static F2[] two;
	public Var draw_line(Var a, Var b, Var c) => draw_line(a, b, c, -1.0, false);
	public Var draw_line(Var a, Var b, Var c, Var w) => draw_line(a, b, c, w, false);
	public Var draw_line(Var a, Var b, Var c, Var w, Var soft) { two = two ?? new F2[2]; two[0] = a.P2; two[1] = b.P2; pen.Line(two, 2, c, w.S, soft.Ok); return default; }
	public Var draw_dashed_line(Var a, Var b, Var c) => draw_dashed_line(a, b, c, -1.0, 2.0, true, false);
	public Var draw_dashed_line(Var a, Var b, Var c, Var w) => draw_dashed_line(a, b, c, w, 2.0, true, false);
	public Var draw_dashed_line(Var a, Var b, Var c, Var w, Var dash) => draw_dashed_line(a, b, c, w, dash, true, false);
	public Var draw_dashed_line(Var a, Var b, Var c, Var w, Var dash, Var align) => draw_dashed_line(a, b, c, w, dash, align, false);
	public Var draw_dashed_line(Var a, Var b, Var c, Var w, Var dash, Var align, Var soft)
	{
		float x = b.X_ - a.X_, y = b.Y_ - a.Y_, l = MathF.Sqrt(x * x + y * y), d = dash.S;
		if (l < 1e-4f || d <= 0) return default;
		int n = Math.Max(1, (int)MathF.Ceiling(l / d));
		if (align.Ok && n % 2 == 0) n--;
		float step = align.Ok ? l / n : d;
		x /= l; y /= l;
		two = two ?? new F2[2];
		for (int i = 0; i < n; i += 2)
		{
			float s = i * step, e = Math.Min(l, s + step);
			two[0] = new F2(a.X_ + x * s, a.Y_ + y * s); two[1] = new F2(a.X_ + x * e, a.Y_ + y * e);
			pen.Line(two, 2, c, w.S, soft.Ok);
		}
		return default;
	}
	public Var draw_polyline(Var p, Var c) => draw_polyline(p, c, -1.0, false);
	public Var draw_polyline(Var p, Var c, Var w) => draw_polyline(p, c, w, false);
	public Var draw_polyline(Var p, Var c, Var w, Var soft) { var q = Points(p, out int n); pen.Line(q, n, c, w.S, soft.Ok); return default; }
	public Var draw_multiline(Var p, Var c, Var w) { var q = Points(p, out int n); two = two ?? new F2[2]; for (int i = 0; i + 1 < n; i += 2) { two[0] = q[i]; two[1] = q[i + 1]; pen.Line(two, 2, c, w.S, false); } return default; }
	public Var draw_colored_polygon(Var p, Var c) { var q = Points(p, out int n); pen.Fill(q, n, c); return default; }
	public Var draw_rect(Var r, Var c) => draw_rect(r, c, true, -1.0, false);
	public Var draw_rect(Var r, Var c, Var fill) => draw_rect(r, c, fill, -1.0, false);
	public Var draw_rect(Var r, Var c, Var fill, Var w) => draw_rect(r, c, fill, w, false);
	public Var draw_rect(Var r, Var c, Var fill, Var w, Var soft)
	{
		if (fill.Ok) { pen.Box(r.X_, r.Y_, r.Z_, r.W_, c); return default; }
		pen.Line(new[] { new F2(r.X_, r.Y_), new F2(r.X_ + r.Z_, r.Y_), new F2(r.X_ + r.Z_, r.Y_ + r.W_), new F2(r.X_, r.Y_ + r.W_), new F2(r.X_, r.Y_) }, 5, c, w.S, soft.Ok);
		return default;
	}
	public Var draw_circle(Var p, Var r, Var c) => draw_circle(p, r, c, true, -1.0, false);
	public Var draw_circle(Var p, Var r, Var c, Var fill) => draw_circle(p, r, c, fill, -1.0, false);
	public Var draw_circle(Var p, Var r, Var c, Var fill, Var w) => draw_circle(p, r, c, fill, w, false);
	public Var draw_circle(Var p, Var r, Var c, Var fill, Var w, Var soft) { if (!fill.Ok) return draw_arc(p, r, 0, Math.PI * 2, 64, c, w, soft); pen.Circle(p.X_, p.Y_, r.S, c, soft.Ok); return default; }
	public Var draw_arc(Var p, Var r, Var a, Var b, Var n, Var c) => draw_arc(p, r, a, b, n, c, -1.0, false);
	public Var draw_arc(Var p, Var r, Var a, Var b, Var n, Var c, Var w) => draw_arc(p, r, a, b, n, c, w, false);
	public Var draw_arc(Var p, Var r, Var a, Var b, Var n, Var c, Var w, Var soft)
	{
		int k = Math.Max(2, (int)n.I);
		var q = new F2[k];
		float s = a.S, d = Math.Max(-MathF.PI * 2, Math.Min(MathF.PI * 2, b.S - s)), z = r.S;
		for (int i = 0; i < k; i++) { float t = s + d * i / (k - 1); q[i] = new F2(p.X_ + MathF.Cos(t) * z, p.Y_ + MathF.Sin(t) * z); }
		if (Math.Abs(Math.Abs(d) - MathF.PI * 2) < 1e-4f) q[k - 1] = q[0];
		pen.Line(q, k, c, w.S, soft.Ok);
		return default;
	}
	public Var draw_set_transform(Var p) => draw_set_transform(p, 0.0, Vector2.ONE);
	public Var draw_set_transform(Var p, Var a) => draw_set_transform(p, a, Vector2.ONE);
	public Var draw_set_transform(Var p, Var a, Var s) { pen.Move(p.P2, a.S, s.P2); return default; }
	public Var draw_string(Var f, Var p, Var s) => draw_string(f, p, s, 0, -1, 16, Color.WHITE);
	public Var draw_string(Var f, Var p, Var s, Var align) => draw_string(f, p, s, align, -1, 16, Color.WHITE);
	public Var draw_string(Var f, Var p, Var s, Var align, Var w) => draw_string(f, p, s, align, w, 16, Color.WHITE);
	public Var draw_string(Var f, Var p, Var s, Var align, Var w, Var size) => draw_string(f, p, s, align, w, size, Color.WHITE);
	public Var draw_string(Var f, Var p, Var s, Var align, Var w, Var size, Var c)
	{
		var font = (Font)f.O_;
		float x = p.X_;
		if (w.R > 0 && align.I != 0) { float l = font.Width(s.Str, size.S); if (l < w.S) x += (w.S - l) * (align.I == 1 ? .5f : 1); }
		pen.Text(font, s.Str, x, p.Y_, size.S, c);
		return default;
	}
	protected override void Joined() { dirty = true; }
	protected override void Gone() { body = null; }
}

public class CanvasLayer : Node
{
	public Var layer = 1, visible = true, offset = Vector2.ZERO, follow_viewport_enabled = false;
	public Var show() { visible = true; return default; }
	public Var hide() { visible = false; return default; }
}

/// <summary>Flat element with a rectangle, focus and mouse.</summary>
public class Control : CanvasItem
{
	public const long PRESET_TOP_LEFT = 0, PRESET_FULL_RECT = 15, PRESET_CENTER = 8, MOUSE_FILTER_STOP = 0, MOUSE_FILTER_PASS = 1, MOUSE_FILTER_IGNORE = 2, FOCUS_NONE = 0, FOCUS_CLICK = 1, FOCUS_ALL = 2,
		CURSOR_ARROW = 0, CURSOR_IBEAM = 1, CURSOR_POINTING_HAND = 2, CURSOR_CROSS = 3, CURSOR_WAIT = 4, CURSOR_BUSY = 5, CURSOR_DRAG = 6, CURSOR_CAN_DROP = 7, CURSOR_FORBIDDEN = 8, CURSOR_MOVE = 13;
	protected Var at = Vector2.ZERO, big = Vector2.ZERO, grow = Vector2.ONE;
	bool full;
	protected readonly Dictionary<string, Var> look = new Dictionary<string, Var>();
	public Var mouse_filter = MOUSE_FILTER_STOP, focus_mode = FOCUS_NONE, tooltip_text = "", mouse_default_cursor_shape = CURSOR_ARROW, clip_contents = false, custom_minimum_size = Vector2.ZERO, pivot_offset = Vector2.ZERO, rotation = 0.0, theme;
	public Var resized = new Signal("resized"), mouse_entered = new Signal("mouse_entered"), mouse_exited = new Signal("mouse_exited"), focus_entered = new Signal("focus_entered"), focus_exited = new Signal("focus_exited"), gui_input = new Signal("gui_input");
	public Var position { get => at; set { at = value; } }
	public Var size { get { Fit(); return big; } set { if (Var.Eq(value, big)) return; big = Var.V2(Math.Max(0, value.X_), Math.Max(0, value.Y_)); dirty = true; Sized(); ((Signal)resized.O_).emit(); } }
	public Var scale { get => grow; set { grow = value; } }
	public Var global_position { get { Whole(out var a, out _); return Var.V2(a.x, a.y); } set { if (up is Control p) { p.Whole(out var a, out var g); at = Var.V2((value.X_ - a.x) / g.x, (value.Y_ - a.y) / g.y); } else at = value; } }
	internal override void Place(out F2 a, out F2 g) { a = new F2(at.X_ + pivot_offset.X_ * (1 - grow.X_), at.Y_ + pivot_offset.Y_ * (1 - grow.Y_)); g = grow.P2; }
	/// <summary>Follows the parent when the whole area is taken.</summary>
	internal void Fit()
	{
		if (!full || !inside) return;
		Var s;
		if (up is Control p) s = p.size; else { Var r = get_viewport_rect(); s = Var.V2(r.Z_, r.W_); }
		if (Var.Eq(s, big)) return;
		big = s; dirty = true; Sized();
		((Signal)resized.O_).emit();
	}
	protected virtual void Sized() { }
	protected override void Joined() { base.Joined(); Fit(); }
	public Var set_anchors_preset(Var k) => set_anchors_and_offsets_preset(k);
	public Var set_anchors_and_offsets_preset(Var k) { full = k.I == PRESET_FULL_RECT; if (full) at = Vector2.ZERO; Fit(); return default; }
	public Var get_rect() => G.Box2(at, size);
	public Var get_global_rect() { Whole(out var a, out var g); return Var.F(Var.RECT2, a.x, a.y, size.X_ * g.x, size.Y_ * g.y); }
	public virtual Var _gui_input(Var e) => default;
	public virtual Var _has_point(Var p) => p.X_ >= 0 && p.Y_ >= 0 && p.X_ < size.X_ && p.Y_ < size.Y_;
	/// <summary>Reaction of the built-in elements.</summary>
	internal virtual void Feel(InputEvent e, F2 p) { }
	public Var accept_event() { View()?.set_input_as_handled(); return default; }
	public Var has_focus() { var v = View(); return v != null && v.Focus == this; }
	public Var grab_focus() { View()?.Take(this); return default; }
	public Var release_focus() { var v = View(); if (v != null && v.Focus == this) v.Take(null); return default; }
	public Var add_theme_font_override(Var n, Var v) => Look(n, v);
	public Var add_theme_font_size_override(Var n, Var v) => Look(n, v);
	public Var add_theme_color_override(Var n, Var v) => Look(n, v);
	public Var add_theme_constant_override(Var n, Var v) => Look(n, v);
	public Var add_theme_stylebox_override(Var n, Var v) => Look("box:" + n.Str, v);
	Var Look(in Var n, in Var v) { look[n.Str] = v; dirty = true; return default; }
	protected Var Of(string n, in Var other) => look.TryGetValue(n, out var v) ? v : other;
	public Var get_theme_color(Var n) => Of(n.Str, Color.WHITE);
	public Var get_theme_font(Var n) => Of(n.Str, default);
	public Var get_theme_font_size(Var n) => Of(n.Str, 16);
	protected override void Left() { var v = View(); if (v != null) { if (v.Focus == this) v.Take(null); v.Forget(this); } base.Left(); }
}

public class StyleBoxFlat : Resource
{
	public Var bg_color = Var.Col(.6f, .6f, .6f), border_color = Var.Col(.8f, .8f, .8f), content_margin_left = -1.0, content_margin_right = -1.0, content_margin_top = -1.0, content_margin_bottom = -1.0, corner_detail = 8, anti_aliasing = true;
	double line, round;
	public Var set_border_width_all(Var w) { line = w.R; return default; }
	public Var set_corner_radius_all(Var r) { round = r.R; return default; }
	internal void Draw(Pen p, float w, float h)
	{
		F2[] Shape(float inset, float r)
		{
			var l = new List<F2>();
			float x0 = inset, y0 = inset, x1 = w - inset, y1 = h - inset;
			r = Math.Max(0, Math.Min(r, Math.Min(x1 - x0, y1 - y0) / 2));
			for (int c = 0; c < 4; c++)
			{
				float cx = c == 0 || c == 3 ? x0 + r : x1 - r, cy = c < 2 ? y0 + r : y1 - r;
				for (int i = 0; i <= 4; i++) { float a = MathF.PI * (1 + c * .5f + i * .125f); l.Add(new F2(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r)); }
			}
			return l.ToArray();
		}
		var s = Shape(0, (float)round);
		p.Fill(s, s.Length, bg_color);
		if (line <= 0) return;
		var e = new List<F2>(Shape((float)line * .5f, (float)(round - line * .5)));
		e.Add(e[0]);
		p.Line(e.ToArray(), e.Count, border_color, (float)line, true);
	}
}

public class ColorRect : Control
{
	Var c = Color.WHITE;
	public Var color { get => c; set { c = value; dirty = true; } }
	internal override void Own() { pen.Box(0, 0, size.X_, size.Y_, c); }
}

public class Label : Control
{
	string words = "";
	Var hor = 0, ver = 0, wrap = 0, trim = 0;
	public Label() { mouse_filter = MOUSE_FILTER_IGNORE; }
	public Var text { get => words; set { if (words == value.Str) return; words = value.Str; dirty = true; } }
	public Var horizontal_alignment { get => hor; set { hor = value; dirty = true; } }
	public Var vertical_alignment { get => ver; set { ver = value; dirty = true; } }
	public Var autowrap_mode { get => wrap; set { wrap = value; dirty = true; } }
	public Var text_overrun_behavior { get => trim; set { trim = value; dirty = true; } }
	public Var clip_text = false;
	Font Face => (Font)Of("font", default).O_;
	List<string> Lines(out Font f, out int s)
	{
		f = Face; s = (int)Of("font_size", 16).I;
		if (f == null) return new List<string>();
		return f.Wrap(words, s, wrap.I != 0 ? size.X_ : 1e9f);
	}
	public Var get_line_count() => Lines(out _, out _).Count;
	public Var get_visible_line_count() { var l = Lines(out var f, out int s); float h = f.get_height(s).S + Of("line_spacing", 3).S; return Math.Min(l.Count, Math.Max(1, (int)((size.Y_ + Of("line_spacing", 3).S) / h))); }
	internal override void Own()
	{
		var l = Lines(out var f, out int s);
		if (f == null || words == "") return;
		float up = f.get_ascent(s).S, down = f.get_descent(s).S, gap = Of("line_spacing", 3).S, step = up + down + gap;
		int n = l.Count, fit = Math.Max(1, (int)((size.Y_ + gap + .01f) / step));
		if (clip_text.Ok || trim.I != 0) n = Math.Min(n, fit);
		float total = n * step - gap, y = ver.I == 1 ? (size.Y_ - total) * .5f : ver.I == 2 ? size.Y_ - total : 0;
		if (y < 0) y = 0;
		Var c = Of("font_color", Color.WHITE);
		for (int i = 0; i < n; i++)
		{
			var t = l[i];
			float w = f.Width(t, s);
			if (trim.I >= 3 && w > size.X_)
			{
				float dots = f.Width("…", s);
				while (t.Length > 0 && f.Width(t, s) + dots > size.X_) t = t.Substring(0, t.Length - 1);
				t += "…";
				w = f.Width(t, s);
			}
			float x = hor.I == 1 ? (size.X_ - w) * .5f : hor.I == 2 ? size.X_ - w : 0;
			if (look.ContainsKey("font_shadow_color")) pen.Text(f, t, Math.Max(0, x) + 1, MathF.Round(y + i * step + up) + 1, s, Of("font_shadow_color", Color.BLACK));
			pen.Text(f, t, Math.Max(0, x), MathF.Round(y + i * step + up), s, c);
		}
	}
}

public class BaseButton : Control
{
	bool off, held, over;
	public Var pressed = new Signal("pressed"), button_down = new Signal("button_down"), button_up = new Signal("button_up"), toggled = new Signal("toggled"), toggle_mode = false, button_pressed = false, action_mode = 1, button_mask = 1, keep_pressed_outside = false;
	public BaseButton() { focus_mode = FOCUS_ALL; }
	public Var disabled { get => off; set { off = value.Ok; dirty = true; } }
	public Var is_pressed() => held && over || button_pressed.Ok;
	public Var is_hovered() => View()?.Over == this;
	public virtual Var _pressed() => default;
	void Fire() { _pressed(); ((Signal)pressed.O_).emit(); }
	internal override void Feel(InputEvent e, F2 p)
	{
		if (off) { held = false; return; }
		if (e is InputEventMouseButton m && m.button_index.I == K.MOUSE_BUTTON_LEFT)
		{
			if (m.pressed.Ok) { held = over = true; ((Signal)button_down.O_).emit(); if (action_mode.I == 0) Fire(); }
			else if (held) { held = false; ((Signal)button_up.O_).emit(); if (action_mode.I == 1 && _has_point(Var.V2(p.x, p.y)).Ok) Fire(); }
			dirty = true;
		}
		else if (e is InputEventMouseMotion && held) { bool now = _has_point(Var.V2(p.x, p.y)).Ok; if (now != over) { over = now; dirty = true; } }
		else if (e is InputEventKey k && !k.echo.Ok && (k.keycode.I == K.KEY_ENTER || k.keycode.I == K.KEY_KP_ENTER || k.keycode.I == K.KEY_SPACE))
		{
			if (k.pressed.Ok) { held = over = true; ((Signal)button_down.O_).emit(); if (action_mode.I == 0) Fire(); }
			else if (held) { held = false; ((Signal)button_up.O_).emit(); if (action_mode.I == 1) Fire(); }
			dirty = true;
			accept_event();
		}
	}
	protected override void Left() { held = false; base.Left(); }
}

/// <summary>Slider with a brass knob.</summary>
public class HSlider : Control
{
	double lo, hi = 100, now, unit = 1;
	bool drag;
	public Var value_changed = new Signal("value_changed"), drag_started = new Signal("drag_started"), drag_ended = new Signal("drag_ended"), editable = true;
	public HSlider() { focus_mode = FOCUS_ALL; mouse_default_cursor_shape = CURSOR_POINTING_HAND; }
	public Var min_value { get => lo; set { lo = value.R; this.value = now; } }
	public Var max_value { get => hi; set { hi = value.R; this.value = now; } }
	public Var step { get => unit; set => unit = value.R; }
	public Var value
	{
		get => now;
		set
		{
			double v = value.R;
			if (unit > 0) v = Math.Floor((v - lo) / unit + .5) * unit + lo;
			v = Math.Max(lo, Math.Min(hi, v));
			if (v == now) return;
			now = v; dirty = true;
			((Signal)value_changed.O_).emit(now);
		}
	}
	internal override void Feel(InputEvent e, F2 p)
	{
		void To() { float r = 9; value = lo + (hi - lo) * Math.Max(0, Math.Min(1, (p.x - r) / Math.Max(1, size.X_ - r * 2))); }
		if (e is InputEventMouseButton m && m.pressed.Ok && (m.button_index.I == K.MOUSE_BUTTON_WHEEL_UP || m.button_index.I == K.MOUSE_BUTTON_WHEEL_DOWN)) { value = now + unit * (m.button_index.I == K.MOUSE_BUTTON_WHEEL_UP ? 1 : -1); accept_event(); }
		else if (e is InputEventMouseButton b && b.button_index.I == K.MOUSE_BUTTON_LEFT) { drag = b.pressed.Ok; if (drag) To(); }
		else if (e is InputEventMouseMotion && drag) To();
		else if (e is InputEventKey k && k.pressed.Ok && (k.keycode.I == K.KEY_LEFT || k.keycode.I == K.KEY_RIGHT)) { value = now + unit * (k.keycode.I == K.KEY_RIGHT ? 1 : -1); accept_event(); }
	}
	internal override void Own()
	{
		float w = size.X_, y = size.Y_ * .5f, x = 9 + (w - 18) * (float)((now - lo) / Math.Max(1e-9, hi - lo));
		pen.Line(new[] { new F2(4, y), new F2(w - 4, y) }, 2, Var.Col(.012f, .075f, .098f), 8, true);
		pen.Line(new[] { new F2(5, y), new F2(x, y) }, 2, Color.Parse("c08d4f"), 4, true);
		pen.Circle(x, y, 9, Color.Parse("071f2b"), true);
		pen.Circle(x, y, 7.4f, Color.Parse(has_focus().Ok ? "ffe2aa" : "edc481"), true);
		pen.Circle(x, y, 2.6f, Color.Parse("116564"), true);
	}
}

/// <summary>One line of text to type in.</summary>
public class LineEdit : Control
{
	/// <summary>Clipboard of the system.</summary>
	public static Func<string> Paste = () => "";
	public static Action<string> Copy = s => { };
	string words = "", ghost = "";
	int caret, mark = -1, most;
	float scroll;
	bool hidden, drag;
	double typed;
	public Var text_changed = new Signal("text_changed"), text_submitted = new Signal("text_submitted"), editable = true, alignment = 0, context_menu_enabled = false, clear_button_enabled = false, select_all_on_focus = false, caret_blink = true;
	public LineEdit() { focus_mode = FOCUS_ALL; mouse_default_cursor_shape = CURSOR_IBEAM; hooks |= Hook.process; }
	public Var text { get => words; set { words = value.Str; caret = Math.Min(caret, words.Length); mark = -1; dirty = true; } }
	public Var placeholder_text { get => ghost; set { ghost = value.Str; dirty = true; } }
	public Var max_length { get => most; set => most = (int)value.I; }
	public Var secret { get => hidden; set { hidden = value.Ok; dirty = true; } }
	public Var caret_column { get => caret; set { caret = (int)Math.Max(0, Math.Min(words.Length, value.I)); mark = -1; dirty = true; } }
	public Var clear() { words = ""; caret = 0; mark = -1; dirty = true; return default; }
	public Var select_all() { mark = 0; caret = words.Length; dirty = true; return default; }
	public Var deselect() { mark = -1; dirty = true; return default; }
	public Var has_selection() => mark >= 0 && mark != caret;
	Font Face => (Font)Of("font", default).O_;
	int Points => (int)Of("font_size", 16).I;
	string Seen => hidden ? new string('•', words.Length) : words;
	StyleBoxFlat Style => (Of("box:" + (has_focus().Ok ? "focus" : "normal"), default).O_ ?? Of("box:normal", default).O_) as StyleBoxFlat;
	float Pad => Style != null ? Math.Max(4, Style.content_margin_left.S) : 4;
	public override Var _process(Var dt) { if (has_focus().Ok && inside) { double old = typed; typed += dt.R; if ((int)(old * 2) != (int)(typed * 2)) dirty = true; } return default; }
	void Changed() { typed = 0; dirty = true; ((Signal)text_changed.O_).emit(words); }
	bool Cut()
	{
		if (mark < 0 || mark == caret) { mark = -1; return false; }
		int a = Math.Min(mark, caret), b = Math.Max(mark, caret);
		words = words.Remove(a, b - a); caret = a; mark = -1;
		return true;
	}
	void Put(string s)
	{
		var clean = new System.Text.StringBuilder();
		// The fonts have no small pictures, and Windows types them as two halves.
		foreach (char c in s) if (c >= 32 && c != 127 && !char.IsSurrogate(c)) clean.Append(c);
		if (clean.Length == 0 && s.Length > 0) return;
		Cut();
		s = clean.ToString();
		if (most > 0 && words.Length + s.Length > most) s = s.Substring(0, Math.Max(0, most - words.Length));
		words = words.Insert(caret, s); caret += s.Length;
		Changed();
	}
	int Column(float x)
	{
		var f = Face;
		if (f == null) return 0;
		x += scroll - Pad;
		var s = Seen;
		float last = 0;
		for (int i = 1; i <= s.Length; i++) { float w = f.Width(s.Substring(0, i), Points); if (x < (last + w) * .5f) return i - 1; last = w; }
		return s.Length;
	}
	internal override void Feel(InputEvent e, F2 p)
	{
		if (e is InputEventMouseButton m && m.button_index.I == K.MOUSE_BUTTON_LEFT)
		{
			drag = m.pressed.Ok;
			if (drag) { if (m.double_click.Ok) select_all(); else { caret = Column(p.x); mark = caret; } typed = 0; dirty = true; }
		}
		else if (e is InputEventMouseMotion && drag) { caret = Column(p.x); dirty = true; }
		else if (e is InputEventKey k && k.pressed.Ok)
		{
			long c = k.keycode.I;
			bool ctrl = k.ctrl_pressed.Ok, shift = k.shift_pressed.Ok;
			void Go(int to) { if (shift) { if (mark < 0) mark = caret; } else mark = -1; caret = Math.Max(0, Math.Min(words.Length, to)); typed = 0; dirty = true; }
			int Word(int d) { int i = caret; while (i + (d < 0 ? -1 : 0) >= 0 && i + (d < 0 ? -1 : 0) < words.Length && words[i + (d < 0 ? -1 : 0)] == ' ') i += d; while (i + (d < 0 ? -1 : 0) >= 0 && i + (d < 0 ? -1 : 0) < words.Length && words[i + (d < 0 ? -1 : 0)] != ' ') i += d; return i; }
			bool used = true;
			if (c == K.KEY_LEFT) Go(!shift && mark >= 0 && mark != caret ? Math.Min(mark, caret) : ctrl ? Word(-1) : caret - 1);
			else if (c == K.KEY_RIGHT) Go(!shift && mark >= 0 && mark != caret ? Math.Max(mark, caret) : ctrl ? Word(1) : caret + 1);
			else if (c == K.KEY_HOME) Go(0);
			else if (c == K.KEY_END) Go(words.Length);
			else if (c == K.KEY_BACKSPACE)
			{
				if (editable.Ok && Cut()) Changed();
				else if (editable.Ok && caret > 0) { int from = ctrl ? Word(-1) : caret - 1; words = words.Remove(from, caret - from); caret = from; Changed(); }
			}
			else if (c == K.KEY_DELETE)
			{
				if (editable.Ok && Cut()) Changed();
				else if (editable.Ok && caret < words.Length) { words = words.Remove(caret, 1); Changed(); }
			}
			else if (c == K.KEY_ENTER || c == K.KEY_KP_ENTER) ((Signal)text_submitted.O_).emit(words);
			else if (ctrl && !k.alt_pressed.Ok && c == K.KEY_A) select_all();
			else if (ctrl && !k.alt_pressed.Ok && (c == K.KEY_C || c == K.KEY_X)) { if (has_selection().Ok && !hidden) { int a = Math.Min(mark, caret), b = Math.Max(mark, caret); Copy(words.Substring(a, b - a)); if (c == K.KEY_X && editable.Ok) { Cut(); Changed(); } } }
			else if (ctrl && !k.alt_pressed.Ok && c == K.KEY_V) { if (editable.Ok) Put(Paste()); }
			else if (k.unicode.I >= 32 && editable.Ok) { if (k.unicode.I <= char.MaxValue) Put(((char)k.unicode.I).ToString()); }
			else used = c != K.KEY_ESCAPE && c != K.KEY_TAB && c != K.KEY_UP && c != K.KEY_DOWN && (c < K.KEY_F1 || c > K.KEY_F12);
			if (used) accept_event();
		}
	}
	internal override void Own()
	{
		var f = Face;
		Style?.Draw(pen, size.X_, size.Y_);
		if (f == null) return;
		int s = Points;
		float up = f.get_ascent(s).S, down = f.get_descent(s).S, y = MathF.Round((size.Y_ - up - down) * .5f + up), pad = Pad, room = size.X_ - pad * 2;
		var t = Seen;
		if (t == "") { pen.Text(f, ghost, pad, y, s, Of("font_placeholder_color", Var.Col(1, 1, 1, .5f))); }
		float at = f.Width(t.Substring(0, caret), s);
		if (at - scroll > room) scroll = at - room;
		if (at < scroll) scroll = at;
		if (f.Width(t, s) <= room) scroll = 0;
		if (mark >= 0 && mark != caret)
		{
			float a = f.Width(t.Substring(0, Math.Min(mark, caret)), s) - scroll, b = f.Width(t.Substring(0, Math.Max(mark, caret)), s) - scroll;
			a = Math.Max(0, a); b = Math.Min(room, b);
			pen.Box(pad + a, y - up, b - a, up + down, Color.Parse("116564"));
		}
		int from = 0, to = t.Length;
		while (from < t.Length && f.Width(t.Substring(0, from + 1), s) < scroll) from++;
		float x0 = f.Width(t.Substring(0, from), s) - scroll;
		while (to > from && x0 + f.Width(t.Substring(from, to - from), s) > room + 2) to--;
		pen.Text(f, t.Substring(from, to - from), pad + Math.Max(0, x0), y, s, Of("font_color", Color.WHITE));
		if (has_focus().Ok && (int)(typed * 2) % 2 == 0) pen.Box(pad + at - scroll, y - up + 1, 1.5f, up + down - 2, Of("caret_color", Color.WHITE));
	}
}

/// <summary>Shows the picture of a viewport below it.</summary>
public class SubViewportContainer : Control
{
	public Var stretch = false, stretch_shrink = 1;
	internal SubViewport Inner { get { foreach (var k in kids) if (k is SubViewport v) return v; return null; } }
	protected override void Sized() { var v = Inner; if (v != null && stretch.Ok) v.size = Var.V2i((long)big.X_, (long)big.Y_); }
}
}
