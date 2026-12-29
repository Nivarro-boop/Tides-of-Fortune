using System;
using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>One material slot of a mesh with its vertex lists. Drawing side and rules read the same lists.</summary>
public sealed class Surface
{
	public long kind = Mesh.PRIMITIVE_TRIANGLES;
	public int count, corners;
	public F3[] points, normals;
	public F4[] colors, tangents;
	public F2[] uv, uv2;
	public int[] bones, index;
	public float[] weights;
	public Var material;
	public Var arrays;
}

public class Mesh : Resource
{
	public const long PRIMITIVE_POINTS = 0, PRIMITIVE_LINES = 1, PRIMITIVE_LINE_STRIP = 2, PRIMITIVE_TRIANGLES = 3, PRIMITIVE_TRIANGLE_STRIP = 4,
		ARRAY_VERTEX = 0, ARRAY_NORMAL = 1, ARRAY_TANGENT = 2, ARRAY_COLOR = 3, ARRAY_TEX_UV = 4, ARRAY_TEX_UV2 = 5, ARRAY_CUSTOM0 = 6, ARRAY_CUSTOM1 = 7, ARRAY_CUSTOM2 = 8, ARRAY_CUSTOM3 = 9, ARRAY_BONES = 10, ARRAY_WEIGHTS = 11, ARRAY_INDEX = 12, ARRAY_MAX = 13;
	internal readonly List<Surface> parts = new List<Surface>();
	/// <summary>Grows with every change of vertices; materials count separately.</summary>
	internal int Version, Dressed;
	/// <summary>True for meshes that change every frame.</summary>
	internal virtual bool Lively => false;
	internal object body;
	Var box;
	public Var custom_aabb;
	protected virtual void Need() { }
	internal List<Surface> Parts { get { Need(); return parts; } }
	protected void Changed() { Version++; box = default; if (body != null) Stage.At.MeshChanged(this); }

	public Var get_surface_count() => Parts.Count;
	public Var surface_get_material(Var i) => Parts[(int)i.I].material;
	public Var surface_set_material(Var i, Var m) { Parts[(int)i.I].material = m; Dressed++; if (body != null) Stage.At.MeshChanged(this); return default; }
	public Var surface_get_arrays(Var i)
	{
		var s = Parts[(int)i.I];
		if (s.arrays.K_ != Var.NIL) return new Arr((Var[])((Arr)s.arrays.O_).a.Clone());
		var a = new Arr();
		a.Resize((int)ARRAY_MAX);
		void L3(long k, F3[] v) { if (v == null) return; var l = new List3(); l.Take(v); a.a[k] = l; }
		void L2(long k, F2[] v) { if (v == null) return; var l = new List2(); l.Take(v); a.a[k] = l; }
		L3(ARRAY_VERTEX, s.points);
		L3(ARRAY_NORMAL, s.normals);
		L2(ARRAY_TEX_UV, s.uv);
		L2(ARRAY_TEX_UV2, s.uv2);
		if (s.colors != null) { var l = new ListC(); l.Take(s.colors); a.a[ARRAY_COLOR] = l; }
		if (s.tangents != null) { var l = new ListF(); var f = new float[s.tangents.Length * 4]; for (int k = 0; k < s.tangents.Length; k++) { var t = s.tangents[k]; f[k * 4] = t.x; f[k * 4 + 1] = t.y; f[k * 4 + 2] = t.z; f[k * 4 + 3] = t.w; } l.Take(f); a.a[ARRAY_TANGENT] = l; }
		if (s.bones != null) { var l = new ListI(); l.Take(s.bones); a.a[ARRAY_BONES] = l; }
		if (s.weights != null) { var l = new ListF(); l.Take(s.weights); a.a[ARRAY_WEIGHTS] = l; }
		if (s.index != null) { var l = new ListI(); l.Take(s.index); a.a[ARRAY_INDEX] = l; }
		return a;
	}
	public Var get_aabb()
	{
		if (custom_aabb.K_ == Var.AABB) return custom_aabb;
		if (box.K_ == Var.AABB) return box;
		F3 lo = default, hi = default;
		bool first = true;
		foreach (var s in Parts)
			for (int i = 0; i < s.count; i++)
			{
				var p = s.points[i];
				if (first) { lo = hi = p; first = false; continue; }
				if (p.x < lo.x) lo.x = p.x; else if (p.x > hi.x) hi.x = p.x;
				if (p.y < lo.y) lo.y = p.y; else if (p.y > hi.y) hi.y = p.y;
				if (p.z < lo.z) lo.z = p.z; else if (p.z > hi.z) hi.z = p.z;
			}
		return box = Var.Box(Var.AABB, new[] { lo.x, lo.y, lo.z, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z });
	}
	public Var get_faces()
	{
		var r = new List3();
		foreach (var s in Parts) if (s.index != null) for (int i = 0; i < s.corners; i++) r.Add(Var.V3(s.points[s.index[i]].x, s.points[s.index[i]].y, s.points[s.index[i]].z));
			else for (int i = 0; i < s.count; i++) r.Add(Var.V3(s.points[i].x, s.points[i].y, s.points[i].z));
		return r;
	}
}

public class ArrayMesh : Mesh
{
	static T[] Take<T>(in Var v) => v.O_ is Pack<T> p ? p.Exact() : null;
	static int[] Whole(in Var v)
	{
		if (v.O_ is ListI l) return l.Exact();
		if (!(v.O_ is Seq s) || s.Count == 0) return null;
		var r = new int[s.Count];
		for (int i = 0; i < r.Length; i++) r[i] = (int)s.At(i).I;
		return r;
	}
	public Var add_surface_from_arrays(Var kind, Var arrays) => add_surface_from_arrays(kind, arrays, default, default, 0);
	public Var add_surface_from_arrays(Var kind, Var arrays, Var shapes, Var lods, Var flags)
	{
		var a = arrays.List;
		var s = new Surface { kind = kind.I, points = Take<F3>(a.At((int)ARRAY_VERTEX)), normals = Take<F3>(a.At((int)ARRAY_NORMAL)), uv = Take<F2>(a.At((int)ARRAY_TEX_UV)), uv2 = Take<F2>(a.At((int)ARRAY_TEX_UV2)),
			colors = Take<F4>(a.At((int)ARRAY_COLOR)), bones = Whole(a.At((int)ARRAY_BONES)), weights = Take<float>(a.At((int)ARRAY_WEIGHTS)), index = Whole(a.At((int)ARRAY_INDEX)) };
		var t = Take<float>(a.At((int)ARRAY_TANGENT));
		if (t != null) { s.tangents = new F4[t.Length / 4]; for (int i = 0; i < s.tangents.Length; i++) s.tangents[i] = new F4(t[i * 4], t[i * 4 + 1], t[i * 4 + 2], t[i * 4 + 3]); }
		if (s.points == null || s.points.Length == 0) { G.Fault("Surface without vertices"); return default; }
		s.count = s.points.Length;
		s.corners = s.index?.Length ?? 0;
		parts.Add(s);
		Changed();
		return default;
	}
	internal void Add(Surface s) { parts.Add(s); Changed(); }
	public Var clear_surfaces() { parts.Clear(); Changed(); return default; }
	public override Var duplicate() { var m = new ArrayMesh { resource_name = resource_name, custom_aabb = custom_aabb }; foreach (var s in parts) { var c = new Surface { kind = s.kind, count = s.count, corners = s.corners, points = s.points, normals = s.normals, colors = s.colors, tangents = s.tangents, uv = s.uv, uv2 = s.uv2, bones = s.bones, index = s.index, weights = s.weights, material = s.material }; m.parts.Add(c); } return m; }
}

/// <summary>Mesh written vertex by vertex, new every frame.</summary>
public class ImmediateMesh : Mesh
{
	internal override bool Lively => true;
	Surface now;
	readonly Stack<Surface> old = new Stack<Surface>();
	F4 color = new F4(1, 1, 1, 1);
	F3 normal = new F3(0, 1, 0);
	F2 uv;
	bool hasColor, hasNormal, hasUv;
	public Var clear_surfaces() { foreach (var s in parts) old.Push(s); parts.Clear(); Changed(); return default; }
	public Var surface_begin(Var kind) => surface_begin(kind, default);
	public Var surface_begin(Var kind, Var material)
	{
		now = old.Count > 0 ? old.Pop() : new Surface { points = new F3[64], normals = new F3[64], colors = new F4[64], uv = new F2[64] };
		now.kind = kind.I; now.material = material; now.count = 0;
		hasColor = hasNormal = hasUv = false;
		return default;
	}
	public Var surface_set_color(Var c) { color = new F4(c.X_, c.Y_, c.Z_, c.W_); hasColor = true; return default; }
	public Var surface_set_normal(Var n) { normal = n.P3; hasNormal = true; return default; }
	public Var surface_set_uv(Var v) { uv = v.P2; hasUv = true; return default; }
	public Var surface_add_vertex(Var p)
	{
		int n = now.count;
		if (n == now.points.Length)
		{
			Array.Resize(ref now.points, n * 2); Array.Resize(ref now.normals, n * 2); Array.Resize(ref now.colors, n * 2); Array.Resize(ref now.uv, n * 2);
		}
		now.points[n] = p.P3;
		now.colors[n] = hasColor ? color : new F4(1, 1, 1, 1);
		now.normals[n] = hasNormal ? normal : new F3(0, 1, 0);
		now.uv[n] = hasUv ? uv : default;
		now.count = n + 1;
		return default;
	}
	public Var surface_end() { if (now.count == 0) G.Fault("Surface without vertices"); else { parts.Add(now); Changed(); } now = null; return default; }
}

/// <summary>Mesh calculated from a few numbers.</summary>
public abstract class PrimitiveMesh : Mesh
{
	Var skin;
	bool built;
	protected readonly List<F3> p = new List<F3>(), n = new List<F3>();
	protected readonly List<F2> t = new List<F2>();
	protected readonly List<int> x = new List<int>();
	public Var material { get => skin; set { skin = value; if (parts.Count > 0) parts[0].material = value; Dressed++; if (body != null) Stage.At.MeshChanged(this); } }
	public Var flip_faces = false;
	protected Var Set(ref Var field, in Var v) { field = v; built = false; Changed(); return default; }
	protected override void Need()
	{
		if (built) return;
		built = true;
		p.Clear(); n.Clear(); t.Clear(); x.Clear();
		Build();
		parts.Clear();
		parts.Add(new Surface { points = p.ToArray(), normals = n.ToArray(), uv = t.ToArray(), index = x.ToArray(), count = p.Count, corners = x.Count, material = skin });
	}
	protected abstract void Build();
	protected void V(float a, float b, float c, float d, float e, float f, float u, float v) { p.Add(new F3(a, b, c)); n.Add(new F3(d, e, f)); t.Add(new F2(u, v)); }
	protected void Quad(int prev, int now, int i) { x.Add(prev + i - 1); x.Add(prev + i); x.Add(now + i - 1); x.Add(prev + i); x.Add(now + i); x.Add(now + i - 1); }
	public Var get_mesh_arrays() => surface_get_arrays(0);
	public override Var duplicate() { var m = (PrimitiveMesh)MemberwiseClone(); m.Fresh(); return m; }
	void Fresh() { body = null; built = false; var f = typeof(Mesh).GetField("parts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f.SetValue(this, new List<Surface>()); }
}

public class BoxMesh : PrimitiveMesh
{
	Var s = Vector3.ONE;
	public Var size { get => s; set => Set(ref s, value); }
	protected override void Build()
	{
		float a = s.X_ / 2, b = s.Y_ / 2, c = s.Z_ / 2;
		void Side(F3 m, F3 r, F3 u)
		{
			int k = p.Count;
			for (int i = 0; i < 4; i++)
			{
				float q = (i & 1) * 2 - 1, w = 1 - (i >> 1) * 2;
				V((m.x + r.x * q + u.x * w) * a, (m.y + r.y * q + u.y * w) * b, (m.z + r.z * q + u.z * w) * c, m.x, m.y, m.z, (i & 1), i >> 1);
			}
			x.Add(k); x.Add(k + 1); x.Add(k + 2); x.Add(k + 1); x.Add(k + 3); x.Add(k + 2);
		}
		Side(new F3(0, 0, 1), new F3(1, 0, 0), new F3(0, 1, 0));
		Side(new F3(0, 0, -1), new F3(-1, 0, 0), new F3(0, 1, 0));
		Side(new F3(1, 0, 0), new F3(0, 0, -1), new F3(0, 1, 0));
		Side(new F3(-1, 0, 0), new F3(0, 0, 1), new F3(0, 1, 0));
		Side(new F3(0, 1, 0), new F3(1, 0, 0), new F3(0, 0, -1));
		Side(new F3(0, -1, 0), new F3(1, 0, 0), new F3(0, 0, 1));
	}
}

public class PlaneMesh : PrimitiveMesh
{
	public const long FACE_X = 0, FACE_Y = 1, FACE_Z = 2;
	protected Var s = Var.V2(2, 2), w = 0, d = 0, o = Vector3.ZERO, face = FACE_Y;
	public Var size { get => s; set => Set(ref s, value); }
	public Var subdivide_width { get => w; set => Set(ref w, value); }
	public Var subdivide_depth { get => d; set => Set(ref d, value); }
	public Var center_offset { get => o; set => Set(ref o, value); }
	public Var orientation { get => face; set => Set(ref face, value); }
	protected override void Build()
	{
		int cols = (int)w.I + 1, rows = (int)d.I + 1;
		long f = face.I;
		int prev = 0, now = 0;
		for (int j = 0; j <= rows; j++)
		{
			for (int i = 0; i <= cols; i++)
			{
				float u = (float)i / cols, v = (float)j / rows, a = -s.X_ / 2 + s.X_ * u, b = -s.Y_ / 2 + s.Y_ * v;
				if (f == FACE_Y) V(-a + o.X_, o.Y_, -b + o.Z_, 0, 1, 0, 1 - u, 1 - v);
				else if (f == FACE_X) V(o.X_, b + o.Y_, a + o.Z_, 1, 0, 0, 1 - u, 1 - v);
				else V(-a + o.X_, b + o.Y_, o.Z_, 0, 0, 1, 1 - u, 1 - v);
				if (i > 0 && j > 0) Quad(prev, now, i);
			}
			prev = now;
			now = p.Count;
		}
	}
}
public class QuadMesh : PlaneMesh { public QuadMesh() { s = Vector2.ONE; face = FACE_Z; } }

public class CylinderMesh : PrimitiveMesh
{
	Var top = .5, foot = .5, h = 2.0, around = 64, along = 4, up = true, down = true;
	public Var top_radius { get => top; set => Set(ref top, value); }
	public Var bottom_radius { get => foot; set => Set(ref foot, value); }
	public Var height { get => h; set => Set(ref h, value); }
	public Var radial_segments { get => around; set => Set(ref around, value); }
	public Var rings { get => along; set => Set(ref along, value); }
	public Var cap_top { get => up; set => Set(ref up, value); }
	public Var cap_bottom { get => down; set => Set(ref down, value); }
	protected override void Build()
	{
		int seg = (int)around.I, rows = (int)along.I + 1, prev = 0, now = 0;
		float a = (float)top.R, b = (float)foot.R, y = (float)h.R, slope = (b - a) / y, l = MathF.Sqrt(1 + slope * slope);
		for (int j = 0; j <= rows; j++)
		{
			float v = (float)j / rows, r = a + (b - a) * v;
			for (int i = 0; i <= seg; i++)
			{
				float u = (float)i / seg, sx = i == seg ? 0 : MathF.Sin(u * MathF.PI * 2), cz = i == seg ? 1 : MathF.Cos(u * MathF.PI * 2);
				V(sx * r, y / 2 - y * v, cz * r, sx / l, slope / l, cz / l, u, v * .5f);
				if (i > 0 && j > 0) Quad(prev, now, i);
			}
			prev = now;
			now = p.Count;
		}
		void Cap(float r, float at, float n)
		{
			int k = p.Count;
			V(0, at, 0, 0, n, 0, n > 0 ? .25f : .75f, .75f);
			for (int i = 0; i <= seg; i++)
			{
				float q = (float)i / seg * MathF.PI * 2, sx = i == seg ? 0 : MathF.Sin(q), cz = i == seg ? 1 : MathF.Cos(q);
				V(sx * r, at, cz * r, 0, n, 0, (sx + 1) * .25f + (n > 0 ? 0 : .5f), 1 - (cz * n + 1) * .25f);
				if (i > 0) { x.Add(k); if (n > 0) { x.Add(p.Count - 1); x.Add(p.Count - 2); } else { x.Add(p.Count - 2); x.Add(p.Count - 1); } }
			}
		}
		if (up.Ok && a > 0) Cap(a, y / 2, 1);
		if (down.Ok && b > 0) Cap(b, -y / 2, -1);
	}
}

public class SphereMesh : PrimitiveMesh
{
	Var r = .5, h = 1.0, around = 64, along = 32, half = false;
	public Var radius { get => r; set => Set(ref r, value); }
	public Var height { get => h; set => Set(ref h, value); }
	public Var radial_segments { get => around; set => Set(ref around, value); }
	public Var rings { get => along; set => Set(ref along, value); }
	public Var is_hemisphere { get => half; set => Set(ref half, value); }
	protected override void Build()
	{
		int seg = (int)around.I, rows = (int)along.I + 1, prev = 0, now = 0;
		float a = (float)r.R, scale = (float)h.R * (half.Ok ? 1 : .5f);
		for (int j = 0; j <= rows; j++)
		{
			float v = (float)j / rows, w = MathF.Sin(MathF.PI * v), y = MathF.Cos(MathF.PI * v);
			if (half.Ok) y = Math.Max(y, 0);
			for (int i = 0; i <= seg; i++)
			{
				float u = (float)i / seg, sx = i == seg ? 0 : MathF.Sin(u * MathF.PI * 2), cz = i == seg ? 1 : MathF.Cos(u * MathF.PI * 2);
				F3 q = new F3(sx * a * w, y * scale, cz * a * w), m = half.Ok && v > .5f ? new F3(0, -1, 0) : Mats.Norm(new F3(sx * w * scale, a * y, cz * w * scale));
				V(q.x, q.y, q.z, m.x, m.y, m.z, u, v);
				if (i > 0 && j > 0) Quad(prev, now, i);
			}
			prev = now;
			now = p.Count;
		}
	}
}

/// <summary>One mesh at many places.</summary>
public class MultiMesh : Resource
{
	public const long TRANSFORM_2D = 0, TRANSFORM_3D = 1;
	Var form;
	int count, shown = -1;
	bool tint, extra;
	internal float[] Places = new float[0];
	internal F4[] Tints, Extras;
	internal int Version;
	internal object body;
	Var box;
	public Var transform_format = TRANSFORM_3D, custom_aabb;
	public Var mesh { get => form; set { form = value; Version++; } }
	public Var use_colors { get => tint; set => tint = value.Ok; }
	public Var use_custom_data { get => extra; set => extra = value.Ok; }
	public Var instance_count
	{
		get => count;
		set
		{
			count = (int)value.I;
			Places = new float[count * 12];
			for (int i = 0; i < count; i++) Places[i * 12] = Places[i * 12 + 4] = Places[i * 12 + 8] = 1;
			Tints = tint ? new F4[count] : null;
			Extras = extra ? new F4[count] : null;
			if (tint) for (int i = 0; i < count; i++) Tints[i] = new F4(1, 1, 1, 1);
			Changed();
		}
	}
	/// <summary>All places in one list: three rows of four numbers each, then colour and custom numbers.</summary>
	public Var buffer
	{
		get
		{
			int step = 12 + (tint ? 4 : 0) + (extra ? 4 : 0);
			var f = new float[count * step];
			for (int i = 0; i < count; i++)
			{
				int k = i * 12, o = i * step;
				for (int r = 0; r < 3; r++) { f[o + r * 4] = Places[k + r * 3]; f[o + r * 4 + 1] = Places[k + r * 3 + 1]; f[o + r * 4 + 2] = Places[k + r * 3 + 2]; f[o + r * 4 + 3] = Places[k + 9 + r]; }
				o += 12;
				if (tint) { f[o] = Tints[i].x; f[o + 1] = Tints[i].y; f[o + 2] = Tints[i].z; f[o + 3] = Tints[i].w; o += 4; }
				if (extra) { f[o] = Extras[i].x; f[o + 1] = Extras[i].y; f[o + 2] = Extras[i].z; f[o + 3] = Extras[i].w; }
			}
			var l = new ListF();
			l.Take(f);
			return l;
		}
		set
		{
			int step = 12 + (tint ? 4 : 0) + (extra ? 4 : 0);
			var l = (ListF)value.O_;
			var f = l.a;
			if (l.Count != count * step) { G.Fault("Buffer has " + l.Count + " numbers instead of " + count * step); return; }
			for (int i = 0; i < count; i++)
			{
				int k = i * 12, o = i * step;
				for (int r = 0; r < 3; r++) { Places[k + r * 3] = f[o + r * 4]; Places[k + r * 3 + 1] = f[o + r * 4 + 1]; Places[k + r * 3 + 2] = f[o + r * 4 + 2]; Places[k + 9 + r] = f[o + r * 4 + 3]; }
				o += 12;
				if (tint) { Tints[i] = new F4(f[o], f[o + 1], f[o + 2], f[o + 3]); o += 4; }
				if (extra) Extras[i] = new F4(f[o], f[o + 1], f[o + 2], f[o + 3]);
			}
			Changed();
		}
	}
	public Var visible_instance_count { get => shown; set { shown = (int)value.I; Version++; } }
	internal int Shown => shown < 0 ? count : Math.Min(shown, count);
	void Changed() { Version++; box = default; }
	public Var set_instance_transform(Var i, Var t) { Array.Copy(t.M, 0, Places, i.I * 12, 12); Changed(); return default; }
	public Var get_instance_transform(Var i) { var m = new float[12]; Array.Copy(Places, i.I * 12, m, 0, 12); return Var.Box(Var.XFORM, m); }
	public Var set_instance_color(Var i, Var c) { Tints[i.I] = new F4(c.X_, c.Y_, c.Z_, c.W_); Version++; return default; }
	public Var get_instance_color(Var i) { var c = Tints[i.I]; return Var.Col(c.x, c.y, c.z, c.w); }
	public Var set_instance_custom_data(Var i, Var c) { Extras[i.I] = new F4(c.X_, c.Y_, c.Z_, c.W_); Version++; return default; }
	public Var get_aabb()
	{
		if (custom_aabb.K_ == Var.AABB) return custom_aabb;
		if (box.K_ == Var.AABB) return box;
		if (!form.Ok || Shown == 0) return G.Box3(Vector3.ZERO, Vector3.ZERO);
		var b = ((Mesh)form.O_).get_aabb().M;
		F3 mid = new F3(b[0] + b[3] / 2, b[1] + b[4] / 2, b[2] + b[5] / 2), size = new F3(b[3] / 2, b[4] / 2, b[5] / 2);
		F3 lo = new F3(1e30f, 1e30f, 1e30f), hi = new F3(-1e30f, -1e30f, -1e30f);
		for (int i = 0, n = Shown; i < n; i++)
		{
			int k = i * 12;
			var m = Places;
			for (int a = 0; a < 3; a++)
			{
				float c = m[k + a * 3] * mid.x + m[k + a * 3 + 1] * mid.y + m[k + a * 3 + 2] * mid.z + m[k + 9 + a], e = Math.Abs(m[k + a * 3]) * size.x + Math.Abs(m[k + a * 3 + 1]) * size.y + Math.Abs(m[k + a * 3 + 2]) * size.z;
				if (a == 0) { lo.x = Math.Min(lo.x, c - e); hi.x = Math.Max(hi.x, c + e); }
				else if (a == 1) { lo.y = Math.Min(lo.y, c - e); hi.y = Math.Max(hi.y, c + e); }
				else { lo.z = Math.Min(lo.z, c - e); hi.z = Math.Max(hi.z, c + e); }
			}
		}
		return box = Var.Box(Var.AABB, new[] { lo.x, lo.y, lo.z, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z });
	}
}
}
