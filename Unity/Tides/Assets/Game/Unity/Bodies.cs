using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using TidesRuntime;
using UnityEngine.Rendering;
using GraphicsBuffer = UnityEngine.GraphicsBuffer;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Meshes, materials and sounds that Unity keeps for things of the game. Unity never lets go of them by itself. The garbage
/// collector notices on a thread of its own when the game has forgotten such a thing, and Unity takes its part back on the main thread.</summary>
public static class Attic
{
	static readonly ConcurrentQueue<U.Object> gone = new ConcurrentQueue<U.Object>();
	/// <summary>How many exist, and how many bytes the meshes among them take on the graphics card.</summary>
	public static int Count { get; private set; }
	public static long Bytes;
	public static T Keep<T>(T o) where T : U.Object { o.hideFlags = U.HideFlags.HideAndDontSave; Count++; return o; }
	/// <summary>Also called by the thread of the garbage collector, so this must not ask Unity anything.</summary>
	public static void Leave(U.Object o) { if (!(o is null)) gone.Enqueue(o); }
	/// <summary>A few per frame, so that a whole island does not cost one long frame.</summary>
	public static void Clear() { for (int i = 0; i < 24 && gone.TryDequeue(out var o); i++) { Bodies.Drop(o); Count--; } }
}

/// <summary>What Unity keeps for one node of the game.</summary>
public sealed class Body
{
	public Node3D node;
	public Scene scene;
	public U.GameObject go;
	public U.Transform t;
	public U.MeshFilter filter;
	public U.MeshRenderer draw;
	public U.GameObject over;
	public Form form;
	/// <summary>First bone in the list of all bones, or -1.</summary>
	public int bone = -1, bones;
	public float near, far;
	public bool ranged, wanted;
	public Swarm swarm;
	public U.Mesh words;
	public int round;
	internal U.Vector3 scale = U.Vector3.one;
}

/// <summary>One world: the game itself or the small one behind a preview picture.</summary>
public sealed class Scene
{
	public World3D of;
	public bool main;
	/// <summary>First layer; the main world uses four of them.</summary>
	public int layer;
	public int count;
	public readonly List<Body> ranged = new List<Body>(), suns = new List<Body>(), lamps = new List<Body>(), swarms = new List<Body>(), words = new List<Body>();
}

/// <summary>Mirrors the nodes of the game as Unity objects. Coordinates are taken over as they are.</summary>
public sealed class Bodies : Backend
{
	public static Bodies At => Stage.At as Bodies;
	public readonly Dictionary<World3D, Scene> scenes = new Dictionary<World3D, Scene>();
	readonly bool[] layers = new bool[32];
	readonly HashSet<Form> stale = new HashSet<Form>();
	internal readonly U.Transform root;
	public readonly Painter painter;
	readonly List<Node3D> poses = new List<Node3D>();

	public Bodies()
	{
		var go = new U.GameObject("World") { hideFlags = U.HideFlags.DontSave };
		root = go.transform;
		dyes.Add(new U.Vector4(1, 1, 1, 1)); dyes.Add(new U.Vector4(1, 1, 1, 1)); dyes.Add(new U.Vector4(1, 1, 1, 1));
		painter = new Painter(this);
	}
	public void Dispose()
	{
		painter.Dispose();
		foreach (var s in scenes.Values) foreach (var b in s.swarms) b.swarm?.Dispose();
		dyeBuffer?.Dispose(); boneBuffer?.Dispose();
		dyeBuffer = boneBuffer = null;
		if (root) Drop(root.gameObject);
	}
	public static void Drop(U.Object o) { if (!o) return; if (U.Application.isPlaying) U.Object.Destroy(o); else U.Object.DestroyImmediate(o); }

	// ------------------------------------------------ worlds
	public Scene SceneOf(World3D w)
	{
		if (scenes.TryGetValue(w, out var s)) return s;
		s = new Scene { of = w, main = SceneTree.Now != null && (SceneTree.Now.root.O_ as Viewport)?.OwnWorld().O_ == w };
		if (s.main) s.layer = 8;
		else for (int i = 12; i < 32; i++) if (!layers[i]) { layers[i] = true; s.layer = i; break; }
		if (s.layer == 0) { s.layer = 31; U.Debug.LogError("Too many small worlds"); }
		return scenes[w] = s;
	}
	void Leave(Scene s)
	{
		if (--s.count > 0 || s.main) return;
		scenes.Remove(s.of);
		layers[s.layer] = false;
	}
	int LayerOf(Scene s, long mask) => !s.main ? s.layer : 8 + ((mask & 1) != 0 ? 0 : (mask & 2) != 0 ? 1 : (mask & 4) != 0 ? 2 : 3);
	public static int Mask(Scene s, long mask) => s.main ? (int)(mask & 15) << 8 : 1 << s.layer;

	// ------------------------------------------------ nodes
	Body Ensure(Node3D n)
	{
		if (n.body is Body have && have.go) return have;
		var b = new Body { node = n, go = new U.GameObject(n.name.Str) { hideFlags = U.HideFlags.DontSave } };
		b.t = b.go.transform;
		b.scene = SceneOf((World3D)n.get_world_3d().O_);
		b.scene.count++;
		b.go.layer = b.scene.layer;
		n.body = b;
		var p = n.Above;
		b.t.SetParent(p == null ? root : Ensure(p).t, false);
		switch (n)
		{
			case MeshInstance3D _:
				b.filter = b.go.AddComponent<U.MeshFilter>();
				b.draw = b.go.AddComponent<U.MeshRenderer>();
				Plainly(b.draw);
				break;
			case Label3D _:
				b.filter = b.go.AddComponent<U.MeshFilter>();
				b.draw = b.go.AddComponent<U.MeshRenderer>();
				Plainly(b.draw);
				b.scene.words.Add(b);
				break;
			case MultiMeshInstance3D _: b.swarm = new Crowd(); b.scene.swarms.Add(b); break;
			case CPUParticles3D _: case GPUParticles3D _: b.swarm = new Sparks(); b.scene.swarms.Add(b); break;
			case DirectionalLight3D _: b.scene.suns.Add(b); break;
			case OmniLight3D _: b.scene.lamps.Add(b); break;
		}
		return b;
	}
	static void Plainly(U.MeshRenderer r)
	{
		r.lightProbeUsage = LightProbeUsage.Off;
		r.reflectionProbeUsage = ReflectionProbeUsage.Off;
		r.motionVectorGenerationMode = U.MotionVectorGenerationMode.ForceNoMotion;
		r.allowOcclusionWhenDynamic = false;
	}
	public override void Left(Node3D n)
	{
		if (!(n.body is Body b)) return;
		n.body = null;
		n.dirt = 0;
		var s = b.scene;
		b.form?.users.Remove(b);
		if (b.bone >= 0) Free(b.bone, b.bones);
		if (b.swarm != null) { b.swarm.Dispose(); s.swarms.Remove(b); }
		if (b.ranged) s.ranged.Remove(b);
		if (n is DirectionalLight3D) s.suns.Remove(b);
		else if (n is OmniLight3D) s.lamps.Remove(b);
		else if (n is Label3D) { s.words.Remove(b); Drop(b.words); }
		if (b.go) { b.go.SetActive(false); Drop(b.go); }
		Leave(s);
	}
	public override void MeshChanged(Mesh m) { if (m.body is Form f) stale.Add(f); }
	public override void MaterialChanged(Material m, string key, in Var v) { (m.body as Dress)?.Changed(key, v); }
	public override void Global(string key, in Var v) { U.Shader.SetGlobalFloat(Dress.Id(key), v.S); }

	public override void Flush(List<Node3D> changed)
	{
		// The list may grow while it is worked through.
		for (int i = 0; i < changed.Count; i++)
		{
			var n = changed[i];
			int d = n.dirt;
			n.dirt = 0;
			if (!n.inside || n.freed) continue;
			var b = Ensure(n);
			if ((d & Node3D.TRS) != 0) Place(b, n);
			if ((d & Node3D.SHOW) != 0 && b.go.activeSelf != n.Shown) b.go.SetActive(n.Shown);
			if ((d & Node3D.LOOK) != 0) Look(b, n);
			if ((d & Node3D.POSE) != 0) poses.Add(n);
		}
		changed.Clear();
		foreach (var n in poses) foreach (var k in n.kids) if (k is MeshInstance3D m && m.body is Body b && b.bone >= 0) Bend(b, (Skeleton3D)n, m);
		poses.Clear();
		foreach (var f in stale)
		{
			f.Fresh();
			for (int i = 0; i < f.users.Count; i++) Wear(f.users[i], (MeshInstance3D)f.users[i].node);
		}
		stale.Clear();
		foreach (var s in scenes.Values)
		{
			foreach (var b in s.swarms) b.swarm.Update(b);
			foreach (var b in s.words) if (b.round != Atlas.Round) Write(b, (Label3D)b.node);
		}
		Attic.Clear();
	}
	void Place(Body b, Node3D n)
	{
		var p = n.Above;
		var up = p == null ? root : Ensure(p).t;
		if (b.t.parent != up) b.t.SetParent(up, false);
		Split(n.Local, out var at, out var turn, out var size);
		b.t.SetLocalPositionAndRotation(at, turn);
		if (size != b.scale) { b.scale = size; b.t.localScale = size; }
	}
	/// <summary>Takes a matrix with three rows of three and a place apart.</summary>
	public static void Split(float[] m, out U.Vector3 at, out U.Quaternion turn, out U.Vector3 size)
	{
		at = new U.Vector3(m[9], m[10], m[11]);
		var x = new U.Vector3(m[0], m[3], m[6]);
		var y = new U.Vector3(m[1], m[4], m[7]);
		var z = new U.Vector3(m[2], m[5], m[8]);
		size = new U.Vector3(x.magnitude, y.magnitude, z.magnitude);
		if (U.Vector3.Dot(U.Vector3.Cross(x, y), z) < 0) { size.x = -size.x; }
		if (Math.Abs(size.x - 1) < 1e-5f) size.x = 1;
		if (Math.Abs(size.y - 1) < 1e-5f) size.y = 1;
		if (Math.Abs(size.z - 1) < 1e-5f) size.z = 1;
		if (size.y < 1e-9f || size.z < 1e-9f || Math.Abs(size.x) < 1e-9f) { turn = U.Quaternion.identity; return; }
		x /= size.x; y /= size.y; z /= size.z;
		float trace = x.x + y.y + z.z;
		if (trace > 0) { float s = MathF.Sqrt(trace + 1) * 2; turn = new U.Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, .25f * s); }
		else if (x.x > y.y && x.x > z.z) { float s = MathF.Sqrt(1 + x.x - y.y - z.z) * 2; turn = new U.Quaternion(.25f * s, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s); }
		else if (y.y > z.z) { float s = MathF.Sqrt(1 + y.y - x.x - z.z) * 2; turn = new U.Quaternion((y.x + x.y) / s, .25f * s, (z.y + y.z) / s, (z.x - x.z) / s); }
		else { float s = MathF.Sqrt(1 + z.z - x.x - y.y) * 2; turn = new U.Quaternion((z.x + x.z) / s, (z.y + y.z) / s, .25f * s, (x.y - y.x) / s); }
		turn.Normalize();
	}

	void Look(Body b, Node3D n)
	{
		if (n is VisualInstance3D v) { int layer = LayerOf(b.scene, v.Mask); if (b.go.layer != layer) { b.go.layer = layer; if (b.over) b.over.layer = layer; } }
		if (n is GeometryInstance3D g)
		{
			b.near = (float)g.Near; b.far = (float)g.Far;
			bool ranged = b.near > 0 || b.far > 0;
			if (ranged != b.ranged) { b.ranged = ranged; if (ranged) b.scene.ranged.Add(b); else { b.scene.ranged.Remove(b); if (b.draw && b.wanted) b.draw.enabled = true; if (b.swarm != null) b.swarm.near = true; } }
		}
		if (n is MeshInstance3D m) Dressed(b, m);
		else if (n is Label3D l) Write(b, l);
		else if (b.swarm != null) b.swarm.Changed(b);
	}
	void Dressed(Body b, MeshInstance3D m)
	{
		var mesh = m.mesh.O_ as Mesh;
		var f = mesh == null ? null : Form.For(mesh);
		if (f != b.form)
		{
			b.form?.users.Remove(b);
			b.form = f;
			f?.users.Add(b);
			b.filter.sharedMesh = f?.mesh;
		}
		if (f != null && m.skin.O_ is Skin skin && m.up is Skeleton3D rig)
		{
			if (b.bone < 0 || b.bones != rig.Count) { if (b.bone >= 0) Free(b.bone, b.bones); b.bones = rig.Count; b.bone = Take(b.bones); }
			Bend(b, rig, m);
			b.draw.SetShaderUserValue((uint)b.bone);
		}
		else if (m.Own != null) b.draw.SetShaderUserValue((uint)Dye(m.Own));
		Wear(b, m);
	}
	readonly List<U.Material> worn = new List<U.Material>();
	void Wear(Body b, MeshInstance3D m)
	{
		var f = b.form;
		b.wanted = f != null && f.parts > 0 && f.mesh;
		if (!b.wanted) { b.draw.enabled = false; if (b.over) b.over.SetActive(false); return; }
		if (b.filter.sharedMesh != f.mesh) b.filter.sharedMesh = f.mesh;
		int kind = b.bone >= 0 ? Dress.BONES : Dress.PLAIN;
		worn.Clear();
		var all = m.material_override.O_ as Material;
		for (int i = 0; i < f.parts; i++)
		{
			var one = all ?? m.get_surface_override_material(i).O_ as Material ?? f.of.Parts[i].material.O_ as Material ?? Blank;
			worn.Add(Dress.For(one).Of(kind));
		}
		b.draw.SetSharedMaterials(worn);
		var box = m.custom_aabb.M;
		if (box[3] > 0 || box[4] > 0) b.draw.localBounds = new U.Bounds(new U.Vector3(box[0] + box[3] / 2, box[1] + box[4] / 2, box[2] + box[5] / 2), new U.Vector3(box[3], box[4], box[5]));
		else if (m.Gap > 0) { var q = f.box; q.Expand((float)m.Gap * 2); b.draw.localBounds = q; }
		b.draw.renderingLayerMask = Flags(m.Cast);
		if (!b.ranged) b.draw.enabled = true;
		var top = m.material_overlay.O_ as Material;
		if (top == null) { if (b.over) b.over.SetActive(false); return; }
		if (!b.over)
		{
			b.over = new U.GameObject("Overlay") { hideFlags = U.HideFlags.DontSave, layer = b.go.layer };
			b.over.transform.SetParent(b.t, false);
			b.over.AddComponent<U.MeshFilter>();
			Plainly(b.over.AddComponent<U.MeshRenderer>());
		}
		b.over.SetActive(true);
		b.over.GetComponent<U.MeshFilter>().sharedMesh = f.mesh;
		var r = b.over.GetComponent<U.MeshRenderer>();
		worn.Clear();
		for (int i = 0; i < f.parts; i++) worn.Add(Dress.For(top).Of(kind));
		r.SetSharedMaterials(worn);
		r.localBounds = b.draw.localBounds;
		r.renderingLayerMask = 1;
		if (b.bone >= 0) r.SetShaderUserValue((uint)b.bone);
	}
	public static readonly StandardMaterial3D Blank = new StandardMaterial3D();
	/// <summary>Bit 1: visible, bit 2: casts a shadow.</summary>
	public static uint Flags(long cast) => cast == GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY ? 2u : cast == 0 ? 1u : 3u;

	// ------------------------------------------------ colours of houses
	public readonly List<U.Vector4> dyes = new List<U.Vector4>();
	readonly Dictionary<(U.Vector4, U.Vector4, U.Vector4), int> dyeAt = new Dictionary<(U.Vector4, U.Vector4, U.Vector4), int>();
	GraphicsBuffer dyeBuffer;
	int dyesSent;
	int Dye(Dictionary<string, Var> own)
	{
		U.Vector4 One(string k) => own.TryGetValue(k, out var c) && c.K_ == Var.COLOR ? Dress.Light(c, 1) : U.Vector4.one;
		var key = (One("dye_wall"), One("dye_roof"), One("dye_trim"));
		if (dyeAt.TryGetValue(key, out var i)) return i;
		dyeAt[key] = i = dyes.Count / 3;
		dyes.Add(key.Item1); dyes.Add(key.Item2); dyes.Add(key.Item3);
		return i;
	}

	// ------------------------------------------------ bones
	U.Vector4[] bones = new U.Vector4[3 * 1024];
	int boneEnd;
	bool bent = true;
	readonly Dictionary<int, Stack<int>> spare = new Dictionary<int, Stack<int>>();
	GraphicsBuffer boneBuffer;
	int Take(int n)
	{
		if (spare.TryGetValue(n, out var s) && s.Count > 0) return s.Pop();
		int at = boneEnd;
		boneEnd += n;
		if (boneEnd * 3 > bones.Length) Array.Resize(ref bones, Math.Max(bones.Length * 2, boneEnd * 3));
		return at;
	}
	void Free(int at, int n) { if (!spare.TryGetValue(n, out var s)) spare[n] = s = new Stack<int>(); s.Push(at); }
	void Bend(Body b, Skeleton3D rig, MeshInstance3D m)
	{
		if (!(m.skin.O_ is Skin skin)) return;
		bent = true;
		int k = b.bone * 3;
		for (int i = 0; i < b.bones; i++, k += 3)
		{
			float[] a = rig.Whole(i), c = skin.Bind[i];
			for (int r = 0; r < 3; r++)
			{
				float x = a[r * 3], y = a[r * 3 + 1], z = a[r * 3 + 2];
				bones[k + r] = new U.Vector4(x * c[0] + y * c[3] + z * c[6], x * c[1] + y * c[4] + z * c[7], x * c[2] + y * c[5] + z * c[8], x * c[9] + y * c[10] + z * c[11] + a[9 + r]);
			}
		}
	}
	/// <summary>Sends colours and bones to the graphics card.</summary>
	public void Send()
	{
		if (dyeBuffer == null || dyeBuffer.count < dyes.Count) { dyeBuffer?.Dispose(); dyeBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Math.Max(192, dyes.Count * 2), 16); dyesSent = 0; }
		if (dyesSent != dyes.Count) { dyeBuffer.SetData(dyes); dyesSent = dyes.Count; }
		if (boneBuffer == null || boneBuffer.count < bones.Length) { boneBuffer?.Dispose(); boneBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, bones.Length, 16); bent = true; }
		if (bent && boneEnd > 0) { boneBuffer.SetData(bones, 0, 0, boneEnd * 3); bent = false; }
		U.Shader.SetGlobalBuffer("_Dyes", dyeBuffer);
		U.Shader.SetGlobalBuffer("_Bones", boneBuffer);
	}

	// ------------------------------------------------ letters in the world
	U.Material front, both;
	void Write(Body b, Label3D l)
	{
		b.round = Atlas.Round;
		var font = l.font.O_ as Font;
		var s = l.text.Str;
		if (font == null || s.Length == 0) { b.draw.enabled = false; b.wanted = false; return; }
		var pen = new Pen();
		float size = l.font_size.S, step = font.get_height(l.font_size).S + l.line_spacing.S, px = l.pixel_size.S;
		var lines = s.Split('\n');
		float top = -step * lines.Length / 2 + font.Face.Ascent * size;
		int border = (int)l.outline_size.I / 2;
		for (int pass = border > 0 ? 0 : 1; pass < 2; pass++)
			for (int i = 0; i < lines.Length; i++)
				pen.Text(font, lines[i], -font.get_string_size(lines[i], 0, -1, l.font_size).X_ / 2, top + i * step, size, pass == 0 ? l.outline_modulate : l.modulate, pass == 0 ? border : 0);
		b.round = Atlas.Round;
		var v = new U.Vector3[pen.Vn]; var c = new U.Color32[pen.Vn]; var uv = new U.Vector2[pen.Vn];
		for (int i = 0; i < pen.Vn; i++)
		{
			var k = pen.V[i];
			v[i] = new U.Vector3(k.x * px + l.offset.X_ * px, -k.y * px + l.offset.Y_ * px, 0);
			c[i] = new U.Color32((byte)k.tint, (byte)(k.tint >> 8), (byte)(k.tint >> 16), (byte)(k.tint >> 24));
			uv[i] = new U.Vector2(k.u, k.v);
		}
		if (!b.words) b.words = new U.Mesh { hideFlags = U.HideFlags.HideAndDontSave };
		b.words.Clear();
		b.words.vertices = v; b.words.colors32 = c; b.words.uv = uv;
		var t = new int[pen.Tn]; Array.Copy(pen.T, t, pen.Tn);
		b.words.triangles = t;
		b.filter.sharedMesh = b.words;
		if (!front) { front = new U.Material(Shelf.Program("Words")) { hideFlags = U.HideFlags.HideAndDontSave }; both = new U.Material(front) { hideFlags = U.HideFlags.HideAndDontSave }; front.SetFloat("_Cull", 2); both.SetFloat("_Cull", 0); }
		b.draw.sharedMaterial = l.double_sided.Ok ? both : front;
		b.draw.renderingLayerMask = 1;
		b.wanted = true;
		if (!b.ranged) b.draw.enabled = true;
	}

	/// <summary>Hides what lies outside its range of sight.</summary>
	public void Range(Scene s, U.Vector3 eye)
	{
		foreach (var b in s.ranged)
		{
			U.Vector3 at = b.draw && b.form != null ? b.t.TransformPoint(b.form.box.center) : b.swarm != null ? b.swarm.box.center : b.t.position;
			float d = U.Vector3.Distance(at, eye);
			bool on = (b.near <= 0 || d >= b.near) && (b.far <= 0 || d < b.far);
			if (b.draw) { on &= b.wanted; if (b.draw.enabled != on) b.draw.enabled = on; }
			else if (b.swarm != null) b.swarm.near = on;
		}
	}

	// ------------------------------------------------ pictures of viewports
	public U.Texture PictureOf(Viewport v) => painter.PictureOf(v);
	public override Var Snapshot(Viewport v) => painter.Snapshot(v);
	public override void ViewportGone(Viewport v) => painter.Gone(v);
	public override double Cpu => painter.Cpu;
	public override double Gpu => painter.Gpu;
	public override long Draws => painter.Draws;
	public override long Triangles => painter.Triangles;
	public override long Objects => painter.Objects;
	public override long Kept => Attic.Count;
	public override long Memory => Interlocked.Read(ref Attic.Bytes) + (long)U.Texture.currentTextureMemory;
}

/// <summary>Many copies of one mesh in one go.</summary>
public abstract class Swarm
{
	public GraphicsBuffer places, extras;
	public int count;
	public Form form;
	public U.Bounds box;
	public bool near = true;
	public uint flags = 1;
	public float hasColor, hasExtra;
	public Material all;
	public readonly U.MaterialPropertyBlock props = new U.MaterialPropertyBlock();
	protected static U.Vector4[] rows = new U.Vector4[768], more = new U.Vector4[512];
	public abstract void Changed(Body b);
	public abstract void Update(Body b);
	public Material Wears(int part) => all ?? form.of.Parts[part].material.O_ as Material ?? Bodies.Blank;
	protected void Room(int n)
	{
		if (rows.Length < n * 3) Array.Resize(ref rows, Math.Max(rows.Length * 2, n * 3));
		if (more.Length < n * 2) Array.Resize(ref more, Math.Max(more.Length * 2, n * 2));
		if (places != null && places.count >= n * 3) return;
		places?.Dispose(); extras?.Dispose();
		int size = Math.Max(16, n + n / 4);
		places = new GraphicsBuffer(GraphicsBuffer.Target.Structured, size * 3, 16);
		extras = new GraphicsBuffer(GraphicsBuffer.Target.Structured, size * 2, 16);
	}
	protected void Send(bool withExtras)
	{
		if (count == 0) return;
		places.SetData(rows, 0, 0, count * 3);
		if (withExtras) extras.SetData(more, 0, 0, count * 2);
		props.SetBuffer("_Places", places);
		props.SetBuffer("_Tints", extras);
		props.SetVector("_CrowdMore", new U.Vector4(hasColor, hasExtra));
	}
	public void Dispose() { places?.Dispose(); extras?.Dispose(); places = extras = null; count = 0; }
}

public sealed class Crowd : Swarm
{
	int version = -1;
	MultiMesh mm;
	U.Bounds local;
	public override void Changed(Body b)
	{
		var n = (MultiMeshInstance3D)b.node;
		if (n.multimesh.O_ != mm) { mm = n.multimesh.O_ as MultiMesh; version = -1; }
		all = n.material_override.O_ as Material;
		flags = Bodies.Flags(n.Cast);
	}
	public override void Update(Body b)
	{
		if (mm == null || !(mm.mesh.O_ is Mesh m)) { count = 0; return; }
		if (version != mm.Version || form == null || form.of != m)
		{
			form = Form.For(m);
			version = mm.Version;
			count = mm.Shown;
			Room(Math.Max(1, count));
			var p = mm.Places;
			for (int i = 0; i < count; i++)
			{
				int k = i * 12, o = i * 3;
				rows[o] = new U.Vector4(p[k], p[k + 1], p[k + 2], p[k + 9]);
				rows[o + 1] = new U.Vector4(p[k + 3], p[k + 4], p[k + 5], p[k + 10]);
				rows[o + 2] = new U.Vector4(p[k + 6], p[k + 7], p[k + 8], p[k + 11]);
			}
			hasColor = mm.Tints != null ? 1 : 0; hasExtra = mm.Extras != null ? 1 : 0;
			if (mm.Tints != null || mm.Extras != null)
				for (int i = 0; i < count; i++)
				{
					if (mm.Tints != null) { var c = mm.Tints[i]; more[i * 2] = new U.Vector4(c.x, c.y, c.z, c.w); }
					if (mm.Extras != null) { var c = mm.Extras[i]; more[i * 2 + 1] = new U.Vector4(c.x, c.y, c.z, c.w); }
				}
			Send(mm.Tints != null || mm.Extras != null);
			var a = mm.get_aabb().M;
			local = new U.Bounds(new U.Vector3(a[0] + a[3] / 2, a[1] + a[4] / 2, a[2] + a[5] / 2), new U.Vector3(a[3], a[4], a[5]));
		}
		else form.Fresh();
		var t = b.t.localToWorldMatrix;
		U.Vector3 e = local.extents;
		box = new U.Bounds(t.MultiplyPoint3x4(local.center), 2 * new U.Vector3(
			Math.Abs(t.m00) * e.x + Math.Abs(t.m01) * e.y + Math.Abs(t.m02) * e.z, Math.Abs(t.m10) * e.x + Math.Abs(t.m11) * e.y + Math.Abs(t.m12) * e.z, Math.Abs(t.m20) * e.x + Math.Abs(t.m21) * e.y + Math.Abs(t.m22) * e.z));
		props.SetMatrix("_Node", t);
	}
}

/// <summary>Rain and sparks, moved here because Unity's own particles know nothing of the nodes.</summary>
public sealed class Sparks : Swarm
{
	struct Bit { public U.Vector3 at, way; public float age, life, size; }
	Bit[] bits = new Bit[0];
	bool on, box_;
	float lifetime, spread, slow, fast, small, big, due;
	U.Vector3 dir, pull, room;
	double seen = -1;
	readonly Random dice = new Random(7);
	float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
	public override void Changed(Body b)
	{
		U.Vector3 V(in Var v) => new U.Vector3(v.X_, v.Y_, v.Z_);
		var g = (GeometryInstance3D)b.node;
		all = g.material_override.O_ as Material;
		flags = 1;
		int amount;
		Mesh m;
		if (g is CPUParticles3D c)
		{
			m = c.mesh.O_ as Mesh; on = c.emitting.Ok; amount = (int)c.amount.I; lifetime = c.lifetime.S; spread = c.spread.S; slow = c.initial_velocity_min.S; fast = c.initial_velocity_max.S; small = c.scale_amount_min.S; big = c.scale_amount_max.S;
			dir = V(c.direction).normalized; pull = V(c.gravity); box_ = c.emission_shape.I == 3; room = V(c.emission_box_extents);
		}
		else
		{
			var q = (GPUParticles3D)g;
			var r = (ParticleProcessMaterial)q.process_material.O_;
			m = q.draw_pass_1.O_ as Mesh; on = q.emitting.Ok; amount = (int)q.amount.I; lifetime = q.lifetime.S;
			if (r != null) { spread = r.spread.S; slow = r.initial_velocity_min.S; fast = r.initial_velocity_max.S; small = r.scale_min.S; big = r.scale_max.S; dir = V(r.direction).normalized; pull = V(r.gravity); box_ = r.emission_shape.I == 3; room = V(r.emission_box_extents); }
		}
		form = m == null ? null : Form.For(m);
		if (bits.Length != amount) { bits = new Bit[amount]; due = 0; }
	}
	public override void Update(Body b)
	{
		double now = Engine.Clock;
		float dt = seen < 0 ? 0 : (float)Math.Min(.1, now - seen);
		seen = now;
		count = 0;
		if (form == null || !b.go.activeInHierarchy) return;
		var t = b.t.localToWorldMatrix;
		if (on) due = Math.Min(bits.Length, due + dt * bits.Length / lifetime);
		int alive = 0;
		U.Vector3 lo = U.Vector3.positiveInfinity, hi = U.Vector3.negativeInfinity;
		Room(Math.Max(1, bits.Length));
		for (int i = 0; i < bits.Length; i++)
		{
			ref var p = ref bits[i];
			p.age += dt;
			if (p.age >= p.life)
			{
				if (!on || due < 1) { p.life = 0; continue; }
				due--;
				var side = U.Vector3.Cross(dir, Math.Abs(dir.y) < .9f ? U.Vector3.up : U.Vector3.right).normalized;
				float a = R(0, 6.2832f), lean = R(0, spread) * U.Mathf.Deg2Rad;
				var way = dir * MathF.Cos(lean) + (side * MathF.Cos(a) + U.Vector3.Cross(dir, side) * MathF.Sin(a)) * MathF.Sin(lean);
				p.way = t.MultiplyVector(way) * R(slow, fast);
				p.at = t.MultiplyPoint3x4(box_ ? new U.Vector3(R(-room.x, room.x), R(-room.y, room.y), R(-room.z, room.z)) : U.Vector3.zero);
				p.age = 0; p.life = lifetime; p.size = R(small, big);
			}
			p.way += pull * dt;
			p.at += p.way * dt;
			int o = alive++ * 3;
			rows[o] = new U.Vector4(p.size, 0, 0, p.at.x); rows[o + 1] = new U.Vector4(0, p.size, 0, p.at.y); rows[o + 2] = new U.Vector4(0, 0, p.size, p.at.z);
			lo = U.Vector3.Min(lo, p.at); hi = U.Vector3.Max(hi, p.at);
		}
		count = alive;
		if (alive == 0) return;
		box = new U.Bounds((lo + hi) / 2, hi - lo + U.Vector3.one * 2);
		hasColor = hasExtra = 0;
		Send(false);
		props.SetMatrix("_Node", U.Matrix4x4.identity);
	}
}
}
