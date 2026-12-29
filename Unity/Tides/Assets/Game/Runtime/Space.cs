using System;
using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>What the drawing side has to provide. The base class draws nothing, so rules and tests run without Unity.</summary>
public class Backend
{
	public virtual void Flush(List<Node3D> changed) { foreach (var n in changed) n.dirt = 0; changed.Clear(); }
	public virtual void Gone(Node3D n) { }
	public virtual void Left(Node3D n) { }
	public virtual void MeshChanged(Mesh m) { }
	public virtual void MaterialChanged(Material m, string key, in Var v) { }
	public virtual void Global(string key, in Var v) { }
	public virtual Var Snapshot(Viewport v) => default;
	public virtual void ViewportGone(Viewport v) { }
	public virtual double Cpu => 0;
	public virtual double Gpu => 0;
	public virtual long Draws => 0;
	public virtual long Triangles => 0;
	public virtual long Objects => 0;
	/// <summary>Meshes, materials and sounds that exist on the drawing side for things of the game.</summary>
	public virtual long Kept => 0;
	/// <summary>Bytes of meshes and pictures on the graphics card.</summary>
	public virtual long Memory => 0;
}

public static class Stage
{
	public static Backend At = new Backend();
	internal static readonly List<Node3D> Changed = new List<Node3D>();
	public static void Flush() => At.Flush(Changed);
}

public class World3D : Resource { }

/// <summary>Node with a place in space. Coordinates are those of the rules: Y up, looking along -Z.</summary>
public class Node3D : Node
{
	public const int TRS = 1, SHOW = 2, LOOK = 4, POSE = 8, ALL = 15;
	static readonly float[] unit = { 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0 };
	protected float[] local = unit;
	F3 turn, size = new F3(1, 1, 1);
	bool turnOld;
	float[] world = unit;
	bool worldOld = true, shown = true, free;
	internal int dirt;
	/// <summary>Object of the drawing side.</summary>
	internal object body;
	public Var visibility_changed = new Signal("visibility_changed");

	internal void Touch(int bits)
	{
		if (!inside) return;
		if (dirt == 0) Stage.Changed.Add(this);
		dirt |= bits;
	}
	protected override void Joined() { dirt = 0; Touch(ALL); Old(); }
	protected override void Left() { Stage.At.Left(this); }
	protected override void Gone() { Stage.At.Gone(this); }
	protected override void Moved() { Touch(TRS); worldOld = false; Old(); }

	/// <summary>Marks the place in the world as outdated, for this node and everything below.</summary>
	internal void Old()
	{
		if (worldOld) return;
		worldOld = true;
		for (int i = 0; i < kids.Count; i++) if (kids[i] is Node3D n && !n.free) n.Old();
	}
	protected void Placed(float[] m) { local = m; Touch(TRS); worldOld = false; Old(); }
	internal virtual float[] Local => local;
	internal bool Free => free;
	internal Node3D Above => free ? null : up as Node3D;
	internal float[] World
	{
		get
		{
			if (!worldOld) return world;
			var p = Above;
			world = p == null ? Local : Join(p.World, Local);
			worldOld = false;
			return world;
		}
	}
	internal static float[] Join(float[] a, float[] b)
	{
		var r = new float[12];
		for (int i = 0; i < 3; i++)
		{
			float x = a[i * 3], y = a[i * 3 + 1], z = a[i * 3 + 2];
			r[i * 3] = x * b[0] + y * b[3] + z * b[6];
			r[i * 3 + 1] = x * b[1] + y * b[4] + z * b[7];
			r[i * 3 + 2] = x * b[2] + y * b[5] + z * b[8];
			r[9 + i] = x * b[9] + y * b[10] + z * b[11] + a[9 + i];
		}
		return r;
	}
	void Fresh() { if (!turnOld) return; turnOld = false; Var b = Mats.BasisOf(Var.Box(Var.XFORM, local)); turn = Mats.Euler(Mats.Ortho(b)).P3; size = Mats.Size(b.M); }
	void Rebuild()
	{
		float cx = MathF.Cos(turn.x), sx = MathF.Sin(turn.x), cy = MathF.Cos(turn.y), sy = MathF.Sin(turn.y), cz = MathF.Cos(turn.z), sz = MathF.Sin(turn.z);
		Placed(new[] {
			(cy * cz + sy * sx * sz) * size.x, (sy * sx * cz - cy * sz) * size.y, sy * cx * size.z,
			cx * sz * size.x, cx * cz * size.y, -sx * size.z,
			(cy * sx * sz - sy * cz) * size.x, (sy * sz + cy * sx * cz) * size.y, cy * cx * size.z,
			local[9], local[10], local[11] });
	}
	static Var V(F3 v) => Var.V3(v.x, v.y, v.z);
	static Var X(float[] m) => Var.Box(Var.XFORM, m);
	static float[] Full(in Var v) { if (v.M.Length == 12) return v.M; var m = new float[12]; Array.Copy(v.M, m, 9); return m; }

	public Var position
	{
		get => Var.V3(local[9], local[10], local[11]);
		set
		{
			if (value.X_ == local[9] && value.Y_ == local[10] && value.Z_ == local[11]) return;
			var m = (float[])local.Clone();
			m[9] = value.X_; m[10] = value.Y_; m[11] = value.Z_;
			Placed(m);
		}
	}
	public Var rotation { get { Fresh(); return V(turn); } set { Fresh(); if (value.X_ == turn.x && value.Y_ == turn.y && value.Z_ == turn.z) return; turn = value.P3; Rebuild(); } }
	public Var rotation_degrees { get => rotation * (180 / Math.PI); set => rotation = value * (Math.PI / 180); }
	public Var scale { get { Fresh(); return V(size); } set { Fresh(); if (value.X_ == size.x && value.Y_ == size.y && value.Z_ == size.z) return; size = value.P3; Rebuild(); } }
	public Var quaternion
	{
		get => Mats.ToQuat(basis);
		set { Fresh(); var b = Mats.ScaleColumns(Mats.FromQuat(value), size); var m = new float[12]; Array.Copy(b.M, m, 9); m[9] = local[9]; m[10] = local[10]; m[11] = local[11]; turnOld = true; Placed(m); }
	}
	public Var basis
	{
		get => Mats.BasisOf(X(local));
		set { var m = new float[12]; Array.Copy(value.M, m, 9); m[9] = local[9]; m[10] = local[10]; m[11] = local[11]; turnOld = true; Placed(m); }
	}
	public Var transform { get => X(Local); set { turnOld = true; Placed(Full(value)); } }
	public Var global_transform
	{
		get => X(World);
		set { var p = Above; transform = p == null ? value : Mats.Mul(Mats.Invert(X(p.World), true), value); }
	}
	public Var global_position
	{
		get { var w = World; return Var.V3(w[9], w[10], w[11]); }
		set { var p = Above; position = p == null ? value : Mats.Mul(Mats.Invert(X(p.World), true), value); }
	}
	public Var global_basis
	{
		get => Mats.BasisOf(X(World));
		set { var w = World; global_transform = Mats.Place(value, new F3(w[9], w[10], w[11])); }
	}
	public Var global_rotation
	{
		get => Mats.Euler(Mats.Ortho(global_basis));
		set { var s = Mats.Size(World); global_basis = Mats.ScaleColumns(Mats.FromEuler(value.P3), s); }
	}
	public Var top_level
	{
		get => free;
		set { if (value.Ok == free) return; var w = X(World); free = value.Ok; if (inside && free) transform = w; Placed(local); }
	}
	public Var visible
	{
		get => shown;
		set { if (value.Ok == shown) return; shown = value.Ok; Touch(SHOW); ((Signal)visibility_changed.O_).emit(); }
	}
	internal bool Shown => shown;
	public Var is_visible_in_tree() { if (!inside) return false; for (Node3D n = this; n != null; n = n.up as Node3D) if (!n.shown) return false; return true; }
	public Var show() { visible = true; return default; }
	public Var hide() { visible = false; return default; }
	public Var look_at(Var at) => look_at(at, Vector3.UP);
	public Var look_at(Var at, Var up) => look_at(at, up, false);
	public Var look_at(Var at, Var up, Var front) => look_at_from_position(global_position, at, up, front);
	public Var look_at_from_position(Var from, Var at) => look_at_from_position(from, at, Vector3.UP, false);
	public Var look_at_from_position(Var from, Var at, Var up) => look_at_from_position(from, at, up, false);
	public Var look_at_from_position(Var from, Var at, Var up, Var front)
	{
		F3 s = Mats.Size(World);
		global_transform = Mats.Place(Mats.ScaleColumns(Mats.Look((at - from).P3, up.P3, front.Ok), s), from.P3);
		return default;
	}
	public Var rotate_object_local(Var axis, Var angle) { transform = Mats.Mul(X(local), Mats.Place(Mats.FromQuat(Mats.FromAxis(axis.P3, angle.S)), default)); return default; }
	public Var rotate_y(Var a) { basis = Mats.Mul(Mats.FromEuler(new F3(0, a.S, 0)), basis); return default; }
	public Var rotate_x(Var a) { basis = Mats.Mul(Mats.FromEuler(new F3(a.S, 0, 0)), basis); return default; }
	public Var rotate_z(Var a) { basis = Mats.Mul(Mats.FromEuler(new F3(0, 0, a.S)), basis); return default; }
	public Var translate(Var v) { transform = Mats.Mul(X(local), Mats.Place(Mats.Identity(), v.P3)); return default; }
	public Var to_global(Var p) => V(Mats.Apply(World, p.P3));
	public Var to_local(Var p) => Mats.Mul(Mats.Invert(X(World), true), p);
	public Var get_world_3d() { for (Node n = this; n != null; n = n.up) if (n is Viewport v) return v.OwnWorld(); return default; }
	public Var force_update_transform() => default;
	public Var reset_physics_interpolation() => default;
	protected override void CopyTo(Node n)
	{
		base.CopyTo(n);
		var o = (Node3D)n;
		o.local = local; o.turn = turn; o.size = size; o.turnOld = turnOld; o.shown = shown; o.free = free;
	}
}

public class VisualInstance3D : Node3D
{
	long mask = 1;
	public Var layers { get => mask; set { mask = value.I; Touch(LOOK); } }
	internal long Mask => mask;
	public virtual Var get_aabb() => G.Box3(Vector3.ZERO, Vector3.ZERO);
	protected override void CopyTo(Node n) { base.CopyTo(n); ((VisualInstance3D)n).mask = mask; }
}

public class GeometryInstance3D : VisualInstance3D
{
	public const long SHADOW_CASTING_SETTING_OFF = 0, SHADOW_CASTING_SETTING_ON = 1, SHADOW_CASTING_SETTING_DOUBLE_SIDED = 2, SHADOW_CASTING_SETTING_SHADOWS_ONLY = 3;
	Var over, above;
	long cast = 1;
	double near, far, nearMargin, farMargin, gap, sheer;
	Var box = G.Box3(Vector3.ZERO, Vector3.ZERO);
	internal Dictionary<string, Var> Own;
	public Var material_override { get => over; set { over = value; Touch(LOOK); } }
	public Var material_overlay { get => above; set { if (Var.Eq(value, above)) return; above = value; Touch(LOOK); } }
	public Var cast_shadow { get => cast; set { cast = value.I; Touch(LOOK); } }
	public Var visibility_range_begin { get => near; set { near = value.R; Touch(LOOK); } }
	public Var visibility_range_end { get => far; set { far = value.R; Touch(LOOK); } }
	public Var visibility_range_begin_margin { get => nearMargin; set { nearMargin = value.R; Touch(LOOK); } }
	public Var visibility_range_end_margin { get => farMargin; set { farMargin = value.R; Touch(LOOK); } }
	public Var extra_cull_margin { get => gap; set { gap = value.R; Touch(LOOK); } }
	public Var transparency { get => sheer; set { sheer = value.R; Touch(LOOK); } }
	public Var custom_aabb { get => box; set { box = value; Touch(LOOK); } }
	public Var ignore_occlusion_culling = false;
	internal double Near => near;
	internal double Far => far;
	internal long Cast => cast;
	internal double Gap => gap;
	public Var set_instance_shader_parameter(Var name, Var v) { Own = Own ?? new Dictionary<string, Var>(); Own[name.Str] = v; Touch(LOOK); return default; }
	public Var get_instance_shader_parameter(Var name) => Own != null && Own.TryGetValue(name.Str, out var v) ? v : default;
	protected override void CopyTo(Node n)
	{
		base.CopyTo(n);
		var o = (GeometryInstance3D)n;
		o.over = over; o.above = above; o.cast = cast; o.near = near; o.far = far; o.nearMargin = nearMargin; o.farMargin = farMargin; o.gap = gap; o.sheer = sheer; o.box = box;
		o.Own = Own == null ? null : new Dictionary<string, Var>(Own);
	}
}

public class MeshInstance3D : GeometryInstance3D
{
	Var form, hide;
	internal List<Var> Swaps;
	public Var mesh { get => form; set { form = value; Touch(LOOK); } }
	public Var skin { get => hide; set { hide = value; Touch(LOOK); } }
	/// <summary>Always the parent here.</summary>
	public Var skeleton = "";
	public Var set_surface_override_material(Var i, Var m) { Swaps = Swaps ?? new List<Var>(); while (Swaps.Count <= i.I) Swaps.Add(default); Swaps[(int)i.I] = m; Touch(LOOK); return default; }
	public Var get_surface_override_material(Var i) => Swaps != null && i.I < Swaps.Count ? Swaps[(int)i.I] : default;
	public Var get_active_material(Var i)
	{
		if (material_override.Ok) return material_override;
		Var s = get_surface_override_material(i);
		return s.Ok ? s : form.Ok ? ((Mesh)form.O_).surface_get_material(i) : default;
	}
	public override Var get_aabb() => form.Ok ? ((Mesh)form.O_).get_aabb() : base.get_aabb();
	protected override void CopyTo(Node n) { base.CopyTo(n); var o = (MeshInstance3D)n; o.form = form; o.hide = hide; o.skeleton = skeleton; o.Swaps = Swaps == null ? null : new List<Var>(Swaps); }
}

public class MultiMeshInstance3D : GeometryInstance3D
{
	Var many;
	public Var multimesh { get => many; set { many = value; Touch(LOOK); } }
	protected override void CopyTo(Node n) { base.CopyTo(n); ((MultiMeshInstance3D)n).many = many; }
}

public class OccluderInstance3D : VisualInstance3D
{
	public Var occluder;
}
public class BoxOccluder3D : Resource
{
	public Var size = Vector3.ONE;
}

/// <summary>Text standing in the world.</summary>
public class Label3D : GeometryInstance3D
{
	string words = "";
	Var face;
	double pixel = .005;
	public Var text { get => words; set { if (words == value.Str) return; words = value.Str; Touch(LOOK); } }
	public Var font { get => face; set { face = value; Touch(LOOK); } }
	public Var pixel_size { get => pixel; set { pixel = value.R; Touch(LOOK); } }
	public Var font_size = 32, outline_size = 12, outline_modulate = Color.BLACK, modulate = Color.WHITE, shaded = false, double_sided = true, line_spacing = 0.0, width = 500.0, billboard = 0, no_depth_test = false, horizontal_alignment = 1, vertical_alignment = 1, offset = Vector2.ZERO;
}

public class Camera3D : Node3D
{
	double angle = 75, near_ = .05, far_ = 4000;
	bool cur;
	public Var fov { get => angle; set { angle = value.R; } }
	public Var near { get => near_; set { near_ = value.R; } }
	public Var far { get => far_; set { far_ = value.R; } }
	public Var cull_mask = 0xFFFFF, environment, h_offset = 0.0, v_offset = 0.0, keep_aspect = 1;
	public Var current { get => View()?.Eye == this || cur && !inside; set { cur = value.Ok; if (inside) { var v = View(); if (v != null) { if (cur) v.Eye = this; else if (v.Eye == this) v.Eye = null; } } } }
	Viewport View() { for (Node n = up; n != null; n = n.up) if (n is Viewport v) return v; return null; }
	protected override void Joined() { base.Joined(); var v = View(); if (v != null && (cur || v.Eye == null)) v.Eye = this; }
	protected override void Left() { var v = View(); if (v != null && v.Eye == this) v.Eye = null; base.Left(); }
	public Var get_camera_rid() => this;
	public Var is_position_in_frustum(Var p)
	{
		var w = World;
		float x = p.X_ - w[9], y = p.Y_ - w[10], z = p.Z_ - w[11];
		float cx = x * w[0] + y * w[3] + z * w[6], cy = x * w[1] + y * w[4] + z * w[7], cz = -(x * w[2] + y * w[5] + z * w[8]);
		F2 s = Size();
		float t = MathF.Tan((float)(angle * Math.PI / 360));
		return cz >= near_ && cz <= far_ && Math.Abs(cy) <= cz * t && Math.Abs(cx) <= cz * t * s.x / s.y;
	}
	public Var make_current() { current = true; return default; }
	F2 Size() { var v = View(); return v == null ? new F2(1440, 810) : v.VisibleSize; }
	public Var is_position_behind(Var p) { var w = World; return (p.X_ - w[9]) * w[2] + (p.Y_ - w[10]) * w[5] + (p.Z_ - w[11]) * w[8] > -near_; }
	public Var unproject_position(Var p)
	{
		var w = World;
		float x = p.X_ - w[9], y = p.Y_ - w[10], z = p.Z_ - w[11];
		float cx = x * w[0] + y * w[3] + z * w[6], cy = x * w[1] + y * w[4] + z * w[7], cz = x * w[2] + y * w[5] + z * w[8];
		F2 s = Size();
		float k = s.y * .5f / MathF.Tan((float)(angle * Math.PI / 360)), d = Math.Max(1e-6f, -cz);
		return Var.V2(s.x * .5f + cx * k / d, s.y * .5f - cy * k / d);
	}
	public Var project_ray_normal(Var at)
	{
		F2 s = Size();
		float k = MathF.Tan((float)(angle * Math.PI / 360)) / (s.y * .5f);
		var v = Mats.Turn(World, Mats.Norm(new F3((at.X_ - s.x * .5f) * k, (s.y * .5f - at.Y_) * k, -1)));
		return Var.V3(v.x, v.y, v.z);
	}
	public Var project_ray_origin(Var at) => global_position;
	public Var project_position(Var at, Var depth) { Var o = global_position, d = project_ray_normal(at); var w = World; float c = -(d.X_ * w[2] + d.Y_ * w[5] + d.Z_ * w[8]); return o + d * (depth.R / Math.Max(1e-5f, c)); }
}

public class Light3D : VisualInstance3D
{
	Var tint = Color.WHITE;
	double power = 1, shine = 1;
	bool casts;
	public Var light_color { get => tint; set { tint = value; Touch(LOOK); } }
	public Var light_energy { get => power; set { if (power == value.R) return; power = value.R; Touch(LOOK); } }
	public Var light_specular { get => shine; set { shine = value.R; Touch(LOOK); } }
	public Var shadow_enabled { get => casts; set { casts = value.Ok; Touch(LOOK); } }
	public Var shadow_bias = .1, shadow_normal_bias = 2.0, shadow_blur = 1.0, light_cull_mask = 0xFFFFFFFF, light_angular_distance = 0.0, light_size = 0.0, light_indirect_energy = 1.0, light_volumetric_fog_energy = 1.0, light_bake_mode = 0;
}
public class DirectionalLight3D : Light3D
{
	public const long SHADOW_ORTHOGONAL = 0, SHADOW_PARALLEL_2_SPLITS = 1, SHADOW_PARALLEL_4_SPLITS = 2;
	public Var shadow_opacity = 1.0, directional_shadow_mode = 2, directional_shadow_blend_splits = false, directional_shadow_max_distance = 100.0, directional_shadow_split_1 = .1, directional_shadow_split_2 = .2, directional_shadow_split_3 = .5, directional_shadow_fade_start = .8, sky_mode = 0;
}
public class OmniLight3D : Light3D
{
	double reach = 5, fall = 1;
	public Var omni_range { get => reach; set { reach = value.R; Touch(LOOK); } }
	public Var omni_attenuation { get => fall; set { fall = value.R; Touch(LOOK); } }
	public Var omni_shadow_mode = 1;
}

public class Skin : Resource { internal float[][] Bind; }

/// <summary>Bones with rest and pose. Poses are local to the parent bone.</summary>
public class Skeleton3D : Node3D
{
	sealed class Bone
	{
		public string name;
		public int up = -1;
		public float[] rest = { 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0 };
		public F3 pos, size = new F3(1, 1, 1);
		public Var spin = Quaternion.IDENTITY;
		public readonly float[] whole = new float[12];
		public bool known;
	}
	readonly List<Bone> bones = new List<Bone>();
	bool old = true;
	internal int Count => bones.Count;
	public Var add_bone(Var name) { bones.Add(new Bone { name = name.Str }); Bent(); return bones.Count - 1; }
	public Var get_bone_count() => bones.Count;
	public Var find_bone(Var name) { var s = name.Str; return bones.FindIndex(b => b.name == s); }
	public Var get_bone_name(Var i) => bones[(int)i.I].name;
	public Var set_bone_parent(Var i, Var p) { bones[(int)i.I].up = (int)p.I; Bent(); return default; }
	public Var get_bone_parent(Var i) => bones[(int)i.I].up;
	public Var set_bone_rest(Var i, Var t) { bones[(int)i.I].rest = t.M; Bent(); return default; }
	public Var get_bone_rest(Var i) => Var.Box(Var.XFORM, bones[(int)i.I].rest);
	public Var set_bone_pose_position(Var i, Var p) { bones[(int)i.I].pos = p.P3; Bent(); return default; }
	public Var set_bone_pose_rotation(Var i, Var q) { bones[(int)i.I].spin = q; Bent(); return default; }
	public Var set_bone_pose_scale(Var i, Var s) { bones[(int)i.I].size = s.P3; Bent(); return default; }
	public Var get_bone_pose_position(Var i) { var p = bones[(int)i.I].pos; return Var.V3(p.x, p.y, p.z); }
	public Var get_bone_pose_rotation(Var i) => bones[(int)i.I].spin;
	public Var get_bone_pose_scale(Var i) { var p = bones[(int)i.I].size; return Var.V3(p.x, p.y, p.z); }
	public Var get_bone_pose(Var i) => Var.Box(Var.XFORM, Bone_((int)i.I));
	public Var get_bone_global_pose(Var i) => Var.Box(Var.XFORM, (float[])Whole((int)i.I).Clone());
	public Var get_bone_global_rest(Var i) => Var.Box(Var.XFORM, Rest((int)i.I));
	void Bent()
	{
		if (old) return;
		old = true;
		Touch(POSE);
		foreach (var k in kids) if (k is BoneAttachment3D a) a.Bent();
	}
	/// <summary>Sets a pose without detours, for figures that move all their bones every frame. Follow with Posed().</summary>
	internal void Put(int i, F3 at, F4 turn, float grow) { var b = bones[i]; b.pos = at; b.spin = Var.F(Var.QUAT, turn.x, turn.y, turn.z, turn.w); b.size = new F3(grow, grow, grow); }
	internal void Rest(int i, F3 at, F4 turn) { Put(i, at, turn, 1); bones[i].rest = Bone_(i); }
	internal void Posed() { old = false; Bent(); }
	static void One(Bone b, float[] r)
	{
		Var q = b.spin;
		float d = q.X_ * q.X_ + q.Y_ * q.Y_ + q.Z_ * q.Z_ + q.W_ * q.W_, s = 2 / d, xs = q.X_ * s, ys = q.Y_ * s, zs = q.Z_ * s, wx = q.W_ * xs, wy = q.W_ * ys, wz = q.W_ * zs,
			xx = q.X_ * xs, xy = q.X_ * ys, xz = q.X_ * zs, yy = q.Y_ * ys, yz = q.Y_ * zs, zz = q.Z_ * zs;
		F3 z = b.size;
		Set(r, (1 - (yy + zz)) * z.x, (xy - wz) * z.y, (xz + wy) * z.z, (xy + wz) * z.x, (1 - (xx + zz)) * z.y, (yz - wx) * z.z, (xz - wy) * z.x, (yz + wx) * z.y, (1 - (xx + yy)) * z.z, b.pos.x, b.pos.y, b.pos.z);
	}
	static void Set(float[] r, float a, float b, float c, float d, float e, float f, float g, float h, float i, float x, float y, float z) { r[0] = a; r[1] = b; r[2] = c; r[3] = d; r[4] = e; r[5] = f; r[6] = g; r[7] = h; r[8] = i; r[9] = x; r[10] = y; r[11] = z; }
	static readonly float[] part = new float[12];
	/// <summary>Bone in the space of the skeleton. The numbers belong to the bone: copy them to keep them.</summary>
	internal float[] Whole(int i)
	{
		if (old)
		{
			old = false;
			foreach (var b in bones) b.known = false;
		}
		var o = bones[i];
		if (o.known) return o.whole;
		if (o.up < 0) One(o, o.whole);
		else
		{
			float[] a = Whole(o.up), r = o.whole;
			One(o, part);
			var b = part;
			for (int k = 0; k < 3; k++)
			{
				float x = a[k * 3], y = a[k * 3 + 1], z = a[k * 3 + 2];
				r[k * 3] = x * b[0] + y * b[3] + z * b[6];
				r[k * 3 + 1] = x * b[1] + y * b[4] + z * b[7];
				r[k * 3 + 2] = x * b[2] + y * b[5] + z * b[8];
				r[9 + k] = x * b[9] + y * b[10] + z * b[11] + a[9 + k];
			}
		}
		o.known = true;
		return o.whole;
	}
	float[] Bone_(int i) { var r = new float[12]; One(bones[i], r); return r; }
	float[] Rest(int i) => bones[i].up < 0 ? bones[i].rest : Join(Rest(bones[i].up), bones[i].rest);
	public Var create_skin_from_rest_transforms()
	{
		var s = new Skin { Bind = new float[bones.Count][] };
		for (int i = 0; i < bones.Count; i++) s.Bind[i] = Mats.Invert(Var.Box(Var.XFORM, Rest(i)), true).M;
		return s;
	}
	public Var reset_bone_poses()
	{
		foreach (var b in bones) { Var t = Var.Box(Var.XFORM, b.rest); b.pos = Mats.Origin(t); b.spin = Mats.ToQuat(Mats.BasisOf(t)); b.size = Mats.Size(b.rest); }
		Bent();
		return default;
	}
}

/// <summary>Follows one bone of the parent skeleton.</summary>
public class BoneAttachment3D : Node3D
{
	Var label = "";
	int at = -1;
	public Var bone_name { get => label; set { label = value; at = -1; Bent(); } }
	public Var bone_idx { get => at; set { at = (int)value.I; Bent(); } }
	internal void Bent() { Placed(local); }
	internal override float[] Local
	{
		get
		{
			if (!(up is Skeleton3D s)) return local;
			if (at < 0) at = (int)s.find_bone(label).I;
			return at < 0 || at >= s.Count ? local : (float[])s.Whole(at).Clone();
		}
	}
}

// ------------------------------------------------ particles and surroundings
public class CPUParticles3D : GeometryInstance3D
{
	public const long EMISSION_SHAPE_POINT = 0, EMISSION_SHAPE_SPHERE = 1, EMISSION_SHAPE_BOX = 3;
	Var form;
	bool on = true;
	public Var mesh { get => form; set { form = value; Touch(LOOK); } }
	public Var emitting { get => on; set { if (on == value.Ok) return; on = value.Ok; Touch(LOOK); } }
	public Var amount = 8, lifetime = 1.0, one_shot = false, preprocess = 0.0, explosiveness = 0.0, randomness = 0.0, speed_scale = 1.0, local_coords = false, direction = Vector3.RIGHT, spread = 45.0, gravity = Var.V3(0, -9.8f, 0),
		initial_velocity_min = 0.0, initial_velocity_max = 0.0, scale_amount_min = 1.0, scale_amount_max = 1.0, emission_shape = 0, emission_box_extents = Vector3.ONE, emission_sphere_radius = 1.0, color = Color.WHITE;
	public Var restart() => default;
}
public class ParticleProcessMaterial : Material
{
	public const long EMISSION_SHAPE_POINT = 0, EMISSION_SHAPE_SPHERE = 1, EMISSION_SHAPE_BOX = 3;
	public Var direction = Vector3.RIGHT, spread = 45.0, gravity = Var.V3(0, -9.8f, 0), initial_velocity_min = 0.0, initial_velocity_max = 0.0, scale_min = 1.0, scale_max = 1.0, emission_shape = 0, emission_box_extents = Vector3.ONE, emission_sphere_radius = 1.0, color = Color.WHITE;
}
public class GPUParticles3D : GeometryInstance3D
{
	Var form, rule;
	bool on = true;
	public Var draw_pass_1 { get => form; set { form = value; Touch(LOOK); } }
	public Var process_material { get => rule; set { rule = value; Touch(LOOK); } }
	public Var emitting { get => on; set { if (on == value.Ok) return; on = value.Ok; Touch(LOOK); } }
	public Var amount = 8, lifetime = 1.0, one_shot = false, preprocess = 0.0, explosiveness = 0.0, randomness = 0.0, speed_scale = 1.0, local_coords = false, visibility_aabb = G.Box3(Var.V3(-4, -4, -4), Var.V3(8, 8, 8)), fixed_fps = 30, interpolate = true;
}

public class Sky : Resource
{
	public const long PROCESS_MODE_AUTOMATIC = 0, PROCESS_MODE_QUALITY = 1, PROCESS_MODE_INCREMENTAL = 2, PROCESS_MODE_REALTIME = 3, RADIANCE_SIZE_32 = 0, RADIANCE_SIZE_64 = 1, RADIANCE_SIZE_128 = 2, RADIANCE_SIZE_256 = 3;
	public Var process_mode = 0, radiance_size = 3, sky_material;
}
public class Environment : Resource
{
	public const long BG_CLEAR_COLOR = 0, BG_COLOR = 1, BG_SKY = 2, AMBIENT_SOURCE_BG = 0, AMBIENT_SOURCE_DISABLED = 1, AMBIENT_SOURCE_COLOR = 2, AMBIENT_SOURCE_SKY = 3, REFLECTION_SOURCE_BG = 0, REFLECTION_SOURCE_DISABLED = 1, REFLECTION_SOURCE_SKY = 2,
		TONE_MAPPER_LINEAR = 0, TONE_MAPPER_REINHARDT = 1, TONE_MAPPER_FILMIC = 2, TONE_MAPPER_ACES = 3, TONE_MAPPER_AGX = 4,
		GLOW_BLEND_MODE_ADDITIVE = 0, GLOW_BLEND_MODE_SCREEN = 1, GLOW_BLEND_MODE_SOFTLIGHT = 2, GLOW_BLEND_MODE_REPLACE = 3, GLOW_BLEND_MODE_MIX = 4;
	public Var background_mode = 0, background_color = Color.BLACK, background_energy_multiplier = 1.0, sky,
		ambient_light_source = 0, ambient_light_color = Color.BLACK, ambient_light_energy = 1.0, ambient_light_sky_contribution = 1.0, reflected_light_source = 0,
		tonemap_mode = 0, tonemap_exposure = 1.0, tonemap_white = 1.0,
		ssao_enabled = false, ssao_radius = 1.0, ssao_intensity = 2.0, ssao_power = 1.5, ssao_detail = .5, ssao_light_affect = 0.0, ssao_ao_channel_affect = 0.0, ssil_enabled = false, ssil_radius = 5.0, ssil_intensity = 1.0,
		glow_enabled = false, glow_intensity = .8, glow_strength = 1.0, glow_bloom = 0.0, glow_blend_mode = 2, glow_hdr_threshold = 1.0, glow_hdr_scale = 2.0,
		fog_enabled = false, fog_light_color = Var.Col(.518f, .553f, .608f), fog_light_energy = 1.0, fog_density = .01, fog_aerial_perspective = 0.0, fog_sky_affect = 1.0, fog_sun_scatter = 0.0,
		adjustment_enabled = false, adjustment_brightness = 1.0, adjustment_contrast = 1.0, adjustment_saturation = 1.0;
}
public class WorldEnvironment : Node
{
	internal static readonly List<WorldEnvironment> All = new List<WorldEnvironment>();
	public Var environment;
	protected override void Joined() { base.Joined(); All.Add(this); }
	protected override void Left() { All.Remove(this); base.Left(); }
}

public static class RenderingServer
{
	public static Var frame_post_draw = new Signal("frame_post_draw"), frame_pre_draw = new Signal("frame_pre_draw");
	public static Var camera_set_transform(Var camera, Var t) { ((Camera3D)camera.O_).global_transform = t; return default; }
	public static string Method = "forward_plus";
	/// <summary>Shadow and occlusion settings for the drawing side.</summary>
	public static long ShadowSize = 2048, ShadowSoft = 2, AoQuality = 2;
	public static Var get_current_rendering_method() => Method;
	public static Var global_shader_parameter_set(Var name, Var v) { Stage.At.Global(name.Str, v); return default; }
	public static Var directional_shadow_atlas_set_size(Var size, Var half) { ShadowSize = size.I; return default; }
	public static Var directional_soft_shadow_filter_set_quality(Var q) { ShadowSoft = q.I; return default; }
	public static Var environment_set_ssao_quality(Var q, Var half, Var target, Var blur, Var from, Var to) { AoQuality = q.I; return default; }
	public static Var viewport_set_measure_render_time(Var rid, Var on) => default;
	public static Var viewport_get_measured_render_time_cpu(Var rid) => Stage.At.Cpu;
	public static Var viewport_get_measured_render_time_gpu(Var rid) => Stage.At.Gpu;
	public static Var get_video_adapter_name() => "";
}
public static class Performance
{
	public const long TIME_FPS = 0, TIME_PROCESS = 1, RENDER_TOTAL_OBJECTS_IN_FRAME = 12, RENDER_TOTAL_PRIMITIVES_IN_FRAME = 13, RENDER_TOTAL_DRAW_CALLS_IN_FRAME = 14, RENDER_VIDEO_MEM_USED = 15, OBJECT_RESOURCE_COUNT = 8, OBJECT_ORPHAN_NODE_COUNT = 9;
	public static Var get_monitor(Var i)
	{
		switch (i.I)
		{
			case TIME_FPS: return Engine.Fps;
			case RENDER_TOTAL_OBJECTS_IN_FRAME: return Stage.At.Objects;
			case RENDER_TOTAL_PRIMITIVES_IN_FRAME: return Stage.At.Triangles;
			case RENDER_TOTAL_DRAW_CALLS_IN_FRAME: return Stage.At.Draws;
			case OBJECT_ORPHAN_NODE_COUNT: return Node.Alive - Node.Placed_;
			case OBJECT_RESOURCE_COUNT: return Stage.At.Kept;
			case RENDER_VIDEO_MEM_USED: return Stage.At.Memory;
		}
		return 0;
	}
}
}
