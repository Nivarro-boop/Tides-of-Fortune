using System;
using System.Collections.Generic;
using System.Diagnostics;
using TidesRuntime;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Environment = TidesRuntime.Environment;
using U = UnityEngine;
using V4 = UnityEngine.Vector4;
using M4 = UnityEngine.Matrix4x4;

namespace Tides.View
{
/// <summary>Draws all viewports of the game: shadows, solid things, sky, sea, glass and smoke, film curve, menus.</summary>
public sealed class Painter
{
	/// <summary>The only Unity camera. It decides when a frame is drawn, not what it shows.</summary>
	public static U.Camera Main;

	/// <summary>Pictures that belong to one viewport.</summary>
	sealed class Canvas
	{
		public U.RenderTexture color, depth, deep, behind, done;
		public int w, h, W, H, samples;
		public bool cover;
		public void Drop() { foreach (var t in new[] { color, depth, deep, behind, done }) if (t) { t.Release(); Bodies.Drop(t); } color = depth = deep = behind = done = null; }
	}
	/// <summary>Place and lens of one look at the world.</summary>
	public struct Lens
	{
		public M4 view, back, proj, both;
		public U.Vector3 eye;
		public float near, far;
		public bool flat;
	}

	readonly Bodies bodies;
	readonly Dictionary<Viewport, Canvas> canvases = new Dictionary<Viewport, Canvas>();
	readonly CommandBuffer cmd = new CommandBuffer { name = "Tides" };
	readonly U.Material picture, sky, flat;
	readonly Flatland flatland;
	U.RenderTexture shadow, lampShadow, skyCube, domeCube;
	readonly Stopwatch watch = new Stopwatch();
	ScriptableRenderContext context;
	U.Camera unity;
	int solidPass, drawn, objects;
	long triangles;
	double cubeDue;
	Environment cubeOf;
	public double Cpu { get; private set; }
	public double Gpu { get; private set; }
	public long Draws { get; private set; }
	public long Triangles { get; private set; }
	public long Objects { get; private set; }

	static readonly ShaderTagId depthTag = new ShaderTagId("Depth"), colorTag = new ShaderTagId("Color");
	static int I(string s) => U.Shader.PropertyToID(s);
	static readonly int view_ = I("_View"), invView = I("_InvView"), proj_ = I("_Proj"), invProj = I("_InvProj"), viewProj = I("_ViewProj"), eye_ = I("_Eye"), screen = I("_Screen"), now = I("_Now"), deep_ = I("_Deep"), behind_ = I("_Behind"),
		from_ = I("_From"), size_ = I("_Size"), corner = I("_Corner"), cornerA = I("_CornerA"), cornerB = I("_CornerB"), cornerMore = I("_CornerMore"), casting = I("_Casting"), face_ = I("_Face"), raw = I("_Raw");
	static readonly int[] glow = { I("_Glow0"), I("_Glow1"), I("_Glow2"), I("_Glow3"), I("_Glow4") };
	const int DEPTH = 0, CORNER = 1, SMOOTH = 2, BRIGHT = 3, DOWN = 4, UP = 5, FILM = 6, WINDOW = 7;

	public Painter(Bodies b)
	{
		bodies = b;
		picture = new U.Material(Shelf.Program("Picture")) { hideFlags = U.HideFlags.HideAndDontSave };
		sky = new U.Material(Shelf.Program("Sky")) { hideFlags = U.HideFlags.HideAndDontSave };
		flatland = new Flatland(this);
	}
	public void Dispose()
	{
		foreach (var c in canvases.Values) c.Drop();
		canvases.Clear();
		foreach (var t in new[] { shadow, lampShadow, skyCube, domeCube }) if (t) { t.Release(); Bodies.Drop(t); }
		Bodies.Drop(picture); Bodies.Drop(sky);
		flatland.Dispose();
		cmd.Release();
	}
	public U.Texture PictureOf(Viewport v) => canvases.TryGetValue(v, out var c) && (c.done ?? c.color) ? (c.done ? c.done : c.color) : U.Texture2D.blackTexture;
	public void Gone(Viewport v) { if (canvases.TryGetValue(v, out var c)) { c.Drop(); canvases.Remove(v); } }
	public Var Snapshot(Viewport v)
	{
		if (!canvases.TryGetValue(v, out var c) || !c.done) return default;
		var q = AsyncGPUReadback.Request(c.done, 0, U.TextureFormat.RGBA32);
		q.WaitForCompletion();
		if (q.hasError) return default;
		var b = q.GetData<byte>().ToArray();
		for (int i = 3; i < b.Length; i += 4) b[i] = 255;
		return new Image(c.done.width, c.done.height, b);
	}

	// ------------------------------------------------ one frame
	public void Frame(ScriptableRenderContext c, U.Camera camera)
	{
		watch.Restart();
		context = c;
		unity = camera;
		drawn = objects = 0;
		triangles = 0;
		cmd.Clear();
		// Pictures are drawn the right way up, which turns every triangle around for Unity.
		cmd.SetInvertCulling(true);
		if (!(SceneTree.Now?.root.O_ is Viewport root)) return;
		bodies.Send();
		U.Shader.SetGlobalFloat(now, (float)(Engine.Clock % 3600));
		var world = bodies.SceneOf((World3D)root.OwnWorld().O_);
		var eye = root.Eye;
		bool sees = eye != null && !root.disable_3d.Ok;
		Lens main = default;
		if (sees)
		{
			var s = root.PixelSize;
			main = Look(eye, s.x / s.y);
			bodies.Range(world, main.eye);
			Suns(world, main, true);
		}
		foreach (var v in SubViewport.All.ToArray())
		{
			long mode = v.render_target_update_mode.I;
			if (mode == SubViewport.UPDATE_DISABLED || v.Eye == null || v.disable_3d.Ok) continue;
			if (mode == SubViewport.UPDATE_ONCE) v.render_target_update_mode = SubViewport.UPDATE_DISABLED;
			else if (v.up is CanvasItem holder && !holder.is_visible_in_tree().Ok) continue;
			var scene = bodies.SceneOf((World3D)v.OwnWorld().O_);
			if (scene.main) { if (sees) Paint(v, scene, false); }
			else { Suns(scene, default, false); Paint(v, scene, true); }
		}
		Dress.Mirrors();
		if (sees) { if (SubViewport.All.Count > 0) Suns(world, main, false, true); Paint(root, world, true); }
		else Blank(root);
		flatland.Draw(cmd, root, Of(root).done);
		if (camera.targetTexture == null || Shown)
		{
			cmd.SetRenderTarget(BuiltinRenderTextureType.CameraTarget, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
			cmd.SetViewport(new U.Rect(0, 0, camera.pixelWidth, camera.pixelHeight));
			cmd.SetGlobalTexture(from_, Of(root).done);
			cmd.SetGlobalFloat("_Plain", 0);
			Full(picture, WINDOW);
		}
		cmd.SetInvertCulling(false);
		context.ExecuteCommandBuffer(cmd);
		context.Submit();
		Cpu = watch.Elapsed.TotalMilliseconds;
		Draws = drawn; Triangles = triangles; Objects = objects;
		if (U.FrameTimingManager.IsFeatureEnabled())
		{
			U.FrameTimingManager.CaptureFrameTimings();
			if (U.FrameTimingManager.GetLatestTimings(1, timing) > 0) Gpu = timing[0].gpuFrameTime;
		}
	}
	readonly U.FrameTiming[] timing = new U.FrameTiming[1];
	/// <summary>Also copies to a camera with an own target, for tests.</summary>
	public bool Shown;

	public static Lens Look(Camera3D c, float aspect)
	{
		var w = c.World;
		// The axes of a camera are always of length one.
		U.Vector3 x = new U.Vector3(w[0], w[3], w[6]).normalized, y = new U.Vector3(w[1], w[4], w[7]).normalized, z = new U.Vector3(w[2], w[5], w[8]).normalized, at = new U.Vector3(w[9], w[10], w[11]);
		float n = c.near.S, f = c.far.S, k = 1 / MathF.Tan(c.fov.S * MathF.PI / 360);
		var p = new M4();
		p.m00 = k / aspect; p.m11 = k; p.m22 = n / (f - n); p.m23 = f * n / (f - n); p.m32 = -1;
		return Make(x, y, z, at, p, n, f, false);
	}
	static Lens Make(U.Vector3 x, U.Vector3 y, U.Vector3 z, U.Vector3 at, M4 p, float n, float f, bool flat)
	{
		var l = new Lens { eye = at, near = n, far = f, flat = flat, proj = p };
		l.back = new M4(new V4(x.x, x.y, x.z, 0), new V4(y.x, y.y, y.z, 0), new V4(z.x, z.y, z.z, 0), new V4(at.x, at.y, at.z, 1));
		var v = M4.identity;
		v.SetRow(0, new V4(x.x, x.y, x.z, -U.Vector3.Dot(x, at)));
		v.SetRow(1, new V4(y.x, y.y, y.z, -U.Vector3.Dot(y, at)));
		v.SetRow(2, new V4(z.x, z.y, z.z, -U.Vector3.Dot(z, at)));
		l.view = v;
		l.both = p * v;
		return l;
	}
	void Use(in Lens l, int w, int h, bool mirror)
	{
		cmd.SetGlobalMatrix(view_, l.view);
		cmd.SetGlobalMatrix(invView, l.back);
		cmd.SetGlobalMatrix(proj_, l.proj);
		cmd.SetGlobalMatrix(invProj, l.proj.inverse);
		cmd.SetGlobalMatrix(viewProj, l.both);
		cmd.SetGlobalVector(eye_, new V4(l.eye.x, l.eye.y, l.eye.z, mirror ? 1 : 0));
		cmd.SetGlobalVector(screen, new V4(w, h, 1f / w, 1f / h));
	}
	readonly U.Plane[] planes = new U.Plane[6];
	void Planes(in M4 m)
	{
		V4 a = m.GetRow(0), b = m.GetRow(1), c = m.GetRow(2), d = m.GetRow(3);
		void Set(int i, V4 q) { float n = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z); planes[i] = new U.Plane(new U.Vector3(q.x, q.y, q.z) / n, q.w / n); }
		Set(0, d + a); Set(1, d - a); Set(2, d + b); Set(3, d - b); Set(4, d - c); Set(5, c);
	}
	CullingResults Cull(in Lens l, int mask)
	{
		// Unity also asks its own camera and drops what lies behind that one, so it takes the same look, in Unity's way of counting depth.
		unity.worldToCameraMatrix = l.view;
		float wide = 1 / l.proj.m00, high = 1 / l.proj.m11;
		unity.projectionMatrix = l.flat ? M4.Ortho(-wide, wide, -high, high, l.near, l.far) : M4.Frustum(-wide * l.near, wide * l.near, -high * l.near, high * l.near, l.near, l.far);
		unity.TryGetCullingParameters(out var p);
		Planes(l.both);
		p.isOrthographic = l.flat;
		p.origin = l.eye;
		p.cullingMatrix = unity.projectionMatrix * l.view;
		p.cullingMask = (uint)mask;
		p.cullingOptions = CullingOptions.None;
		p.cullingPlaneCount = 6;
		for (int i = 0; i < 6; i++) p.SetCullingPlane(i, planes[i]);
		return context.Cull(ref p);
	}
	void Renderers(in CullingResults found, in Lens l, ShaderTagId tag, int low, int high, uint flags, SortingCriteria order)
	{
		var sort = new SortingSettings(unity) { criteria = order, worldToCameraMatrix = l.view, cameraPosition = l.eye, distanceMetric = l.flat ? DistanceMetric.Orthographic : DistanceMetric.Perspective };
		var how = new DrawingSettings(tag, sort) { enableInstancing = false, perObjectData = PerObjectData.None };
		var which = new FilteringSettings(new RenderQueueRange(low, high)) { renderingLayerMask = flags };
		var list = new RendererListParams(found, how, which);
		cmd.DrawRendererList(context.CreateRendererList(ref list));
		drawn++;
	}
	/// <summary>Copies: grass, trees, smoke, rain.</summary>
	void Swarms(Scene s, int mask, uint flags, bool depth, bool clear)
	{
		foreach (var b in s.swarms)
		{
			var q = b.swarm;
			if (q.count == 0 || !q.near || (q.flags & flags) == 0 || q.form == null || !q.form.mesh || (1 << b.go.layer & mask) == 0 || !b.go.activeInHierarchy) continue;
			if (!U.GeometryUtility.TestPlanesAABB(planes, q.box)) continue;
			for (int k = 0; k < q.form.parts; k++)
			{
				var d = Dress.For(q.Wears(k));
				if (d.Clear != clear) continue;
				var m = d.Of(Dress.CROWD);
				int pass = m.passCount > 1 ? depth ? 0 : 1 : depth ? -1 : 0;
				if (pass < 0) continue;
				cmd.DrawMeshInstancedProcedural(q.form.mesh, k, m, pass, q.count, q.props);
				drawn++;
				triangles += q.form.triangles * q.count;
			}
		}
	}
	public void Full(U.Material m, int pass) => cmd.DrawProcedural(M4.identity, m, pass, U.MeshTopology.Triangles, 3, 1);

	// ------------------------------------------------ light
	readonly V4[] sunDir = new V4[4], sunColor = new V4[4], lampAt = new V4[32], lampColor = new V4[32], lampMore = new V4[32];
	readonly M4[] shadowAt = new M4[4], lampShadowAt = new M4[12];
	readonly List<(float, Body)> near = new List<(float, Body)>();
	static U.RenderTexture ShadowMap(int w, int h)
	{
		var d = new U.RenderTextureDescriptor(w, h, GraphicsFormat.None, GraphicsFormat.D32_SFloat) { shadowSamplingMode = ShadowSamplingMode.CompareDepths };
		var t = new U.RenderTexture(d) { filterMode = U.FilterMode.Bilinear, wrapMode = U.TextureWrapMode.Clamp, hideFlags = U.HideFlags.HideAndDontSave, name = "Shadow" };
		t.Create();
		return t;
	}
	static readonly M4 toPicture = new M4(new V4(.5f, 0, 0, 0), new V4(0, -.5f, 0, 0), new V4(0, 0, 1, 0), new V4(.5f, .5f, 0, 1));

	/// <summary>Collects the lights of a world and draws the shadows of its sun.</summary>
	void Suns(Scene s, in Lens main, bool shadows, bool again = false)
	{
		int n = 0;
		Body caster = null;
		foreach (var b in s.suns)
		{
			var l = (DirectionalLight3D)b.node;
			if (n == 4 || !l.visible.Ok || l.light_energy.R <= 0) continue;
			var w = l.World;
			var d = new U.Vector3(w[2], w[5], w[8]).normalized;
			if (n == 0 && l.shadow_enabled.Ok) caster = b;
			sunDir[n] = new V4(d.x, d.y, d.z, l.light_specular.S);
			sunColor[n++] = Dress.Light(l.light_color, 1) * l.light_energy.S;
		}
		cmd.SetGlobalVectorArray("_SunDir", sunDir);
		cmd.SetGlobalVectorArray("_SunColor", sunColor);
		cmd.SetGlobalInt("_SunCount", n);
		if (again) { if (caster != null) cmd.SetGlobalVector("_ShadowMore", shadowMore); return; }
		if (!shadows || caster == null) { cmd.SetGlobalVector("_ShadowMore", V4.zero); if (!shadow) shadow = ShadowMap(16, 16); cmd.SetGlobalTexture("_Shadow", shadow); if (shadows) shadowMore = V4.zero; return; }
		Cascades(s, (DirectionalLight3D)caster.node, main);
	}
	V4 shadowMore;
	void Cascades(Scene s, DirectionalLight3D sun, in Lens main)
	{
		int steps = sun.directional_shadow_mode.I == DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS ? 4 : sun.directional_shadow_mode.I == DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS ? 2 : 1;
		int size = (int)RenderingServer.ShadowSize, tile = steps == 1 ? size : size / 2, w = steps == 1 ? size : size, h = steps == 4 ? size : tile;
		if (!shadow || shadow.width != w || shadow.height != h) { if (shadow) { shadow.Release(); Bodies.Drop(shadow); } shadow = ShadowMap(w, h); }
		float reach = Math.Min(sun.directional_shadow_max_distance.S, main.far);
		var ends = new V4(steps > 1 ? sun.directional_shadow_split_1.S * reach : reach, steps > 2 ? sun.directional_shadow_split_2.S * reach : reach, steps > 2 ? sun.directional_shadow_split_3.S * reach : reach, reach);
		var texels = V4.zero;
		U.Vector3 z = new U.Vector3(sunDir[0].x, sunDir[0].y, sunDir[0].z), x = U.Vector3.Cross(Math.Abs(z.y) < .99f ? U.Vector3.up : U.Vector3.right, z).normalized, y = U.Vector3.Cross(z, x);
		cmd.SetRenderTarget(shadow, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.ClearRenderTarget(true, false, U.Color.clear, 1);
		cmd.SetGlobalFloat(casting, 1);
		cmd.SetGlobalDepthBias(1, 2.2f);
		float a = 1 / main.proj.m00, b = 1 / main.proj.m11, spread = a * a + b * b, start = main.near;
		int mask = Bodies.Mask(s, 1 | 8);
		U.Vector3 ahead = -new U.Vector3(main.back.m02, main.back.m12, main.back.m22);
		for (int i = 0; i < steps; i++)
		{
			float end = ends[i], n0 = i == 0 ? main.near : ends[i - 1] * .94f;
			// Smallest ball around the slice of the view; it keeps its size while the camera turns.
			float mid = Math.Min(end, (n0 + end) * .5f * (1 + spread)), r = MathF.Sqrt(Math.Max((end - mid) * (end - mid) + end * end * spread, (n0 - mid) * (n0 - mid) + n0 * n0 * spread));
			r = MathF.Ceiling(r * 8) / 8;
			float texel = 2 * r / tile;
			texels[i] = texel;
			var c = main.eye + ahead * mid;
			// Whole texels, so edges do not crawl.
			float cx = MathF.Round(U.Vector3.Dot(c, x) / texel) * texel, cy = MathF.Round(U.Vector3.Dot(c, y) / texel) * texel, cz = U.Vector3.Dot(c, z);
			const float up = 180;
			float near = 0, far = up + r + 30;
			var at = x * cx + y * cy + z * (cz + up);
			var p = M4.identity;
			p.m00 = 1 / r; p.m11 = 1 / r; p.m22 = 1 / (far - near); p.m23 = far / (far - near);
			var l = Make(x, y, z, at, p, near, far, true);
			int tx = i % 2, ty = i / 2;
			var found = Cull(l, mask);
			cmd.SetViewport(new U.Rect(tx * tile, ty * tile, tile, tile));
			Use(l, tile, tile, false);
			Renderers(found, l, depthTag, 0, 2500, 2, SortingCriteria.CommonOpaque);
			Swarms(s, mask, 2, true, false);
			var place = M4.identity;
			float px = (float)tile / w, py = (float)tile / h;
			place.m00 = px; place.m11 = py; place.m03 = tx * px; place.m13 = ty * py;
			shadowAt[i] = place * toPicture * l.both;
		}
		for (int i = steps; i < 4; i++) shadowAt[i] = shadowAt[steps - 1];
		cmd.SetGlobalDepthBias(0, 0);
		cmd.SetGlobalFloat(casting, 0);
		cmd.SetGlobalTexture("_Shadow", shadow);
		cmd.SetGlobalMatrixArray("_ShadowAt", shadowAt);
		cmd.SetGlobalVector("_ShadowEnd", ends);
		cmd.SetGlobalVector("_ShadowTexel", texels);
		shadowMore = new V4(1, 1f / w, reach * sun.directional_shadow_fade_start.S, reach);
		cmd.SetGlobalVector("_ShadowMore", shadowMore);
		cmd.SetGlobalVector("_ShadowLook", new V4(steps, sun.directional_shadow_blend_splits.Ok ? .12f : .04f, sun.shadow_opacity.S, RenderingServer.ShadowSoft));
		cmd.SetGlobalVector("_ShadowSize", new V4(w, h, 1f / w, 1f / h));
	}
	static readonly U.Vector3[] faceZ = { U.Vector3.right, U.Vector3.left, U.Vector3.up, U.Vector3.down, U.Vector3.forward, U.Vector3.back }, faceY = { U.Vector3.up, U.Vector3.up, U.Vector3.forward, U.Vector3.forward, U.Vector3.up, U.Vector3.up };
	void Lamps(Scene s, in Lens eye)
	{
		near.Clear();
		Planes(eye.both);
		foreach (var b in s.lamps)
		{
			var l = (OmniLight3D)b.node;
			if (l.light_energy.R <= .001 || !b.go.activeInHierarchy) continue;
			var w = l.World;
			float r = l.omni_range.S;
			var at = new U.Vector3(w[9], w[10], w[11]);
			bool seen = true;
			for (int i = 0; i < 4 && seen; i++) seen = planes[i].GetDistanceToPoint(at) > -r;
			if (seen) near.Add((U.Vector3.Distance(at, eye.eye) - r, b));
		}
		near.Sort((a, b) => a.Item1.CompareTo(b.Item1));
		int n = Math.Min(32, near.Count), slots = 0;
		for (int i = 0; i < n; i++)
		{
			var l = (OmniLight3D)near[i].Item2.node;
			var w = l.World;
			lampAt[i] = new V4(w[9], w[10], w[11], 1 / Math.Max(.01f, l.omni_range.S));
			var c = Dress.Light(l.light_color, 1) * l.light_energy.S;
			lampColor[i] = new V4(c.x, c.y, c.z, l.light_specular.S);
			int slot = -1;
			if (l.shadow_enabled.Ok && slots < 2) { slot = slots++; LampShadow(s, new U.Vector3(w[9], w[10], w[11]), l.omni_range.S, slot); }
			lampMore[i] = new V4(l.omni_attenuation.S, slot);
		}
		cmd.SetGlobalVectorArray("_LampAt", lampAt);
		cmd.SetGlobalVectorArray("_LampColor", lampColor);
		cmd.SetGlobalVectorArray("_LampMore", lampMore);
		cmd.SetGlobalInt("_LampCount", n);
		if (!lampShadow) lampShadow = ShadowMap(16, 16);
		cmd.SetGlobalTexture("_LampShadow", lampShadow);
		if (slots > 0) { cmd.SetGlobalMatrixArray("_LampShadowAt", lampShadowAt); cmd.SetGlobalVector("_LampShadowMore", new V4(1f / lampShadow.width, .0012f)); }
	}
	void LampShadow(Scene s, U.Vector3 at, float range, int slot)
	{
		const int tile = 512;
		if (!lampShadow || lampShadow.width != tile * 6) { if (lampShadow) { lampShadow.Release(); Bodies.Drop(lampShadow); } lampShadow = ShadowMap(tile * 6, tile * 2); }
		cmd.SetRenderTarget(lampShadow, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
		if (slot == 0) cmd.ClearRenderTarget(true, false, U.Color.clear, 1);
		cmd.SetGlobalFloat(casting, 1);
		cmd.SetGlobalDepthBias(1, 2);
		int mask = Bodies.Mask(s, 1);
		const float n = .06f;
		for (int i = 0; i < 6; i++)
		{
			// A little more than a quarter turn, so soft edges find their neighbours.
			const float k = .985f;
			var p = new M4();
			p.m00 = k; p.m11 = k; p.m22 = n / (range - n); p.m23 = range * n / (range - n); p.m32 = -1;
			U.Vector3 z = -faceZ[i], x = U.Vector3.Cross(faceY[i], z), y = U.Vector3.Cross(z, x);
			var l = Make(x, y, z, at, p, n, range, false);
			var found = Cull(l, mask);
			cmd.SetViewport(new U.Rect(i * tile, slot * tile, tile, tile));
			Use(l, tile, tile, false);
			Renderers(found, l, depthTag, 0, 2500, 2, SortingCriteria.CommonOpaque);
			Swarms(s, mask, 2, true, false);
			var place = M4.identity;
			place.m00 = 1 / 6f; place.m11 = .5f; place.m03 = i / 6f; place.m13 = slot * .5f;
			lampShadowAt[slot * 6 + i] = place * toPicture * l.both;
		}
		cmd.SetGlobalDepthBias(0, 0);
		cmd.SetGlobalFloat(casting, 0);
	}

	/// <summary>Reads back every step of the last picture, for finding mistakes.</summary>
	public string Inspect(Viewport v, string folder)
	{
		var t = new System.Text.StringBuilder();
		var c = Of(v);
		foreach (var (name, r) in new[] { ("depth", c.deep), ("color", c.behind), ("shadow", shadow) })
		{
			if (!r) { t.Append(name + " missing; "); continue; }
			var q = AsyncGPUReadback.Request(r, 0, r == shadow ? U.TextureFormat.RFloat : name == "color" ? U.TextureFormat.RGBAFloat : U.TextureFormat.RFloat);
			q.WaitForCompletion();
			if (q.hasError) { t.Append(name + " unreadable; "); continue; }
			var f = q.GetData<float>();
			double sum = 0, max = 0; int some = 0;
			for (int i = 0; i < f.Length; i++) { sum += f[i]; max = Math.Max(max, f[i]); if (f[i] > 0) some++; }
			t.Append(name + " " + r.width + "x" + r.height + " mean " + (sum / f.Length).ToString("0.0000") + " max " + max.ToString("0.000") + " filled " + (100.0 * some / f.Length).ToString("0") + "%; ");
		}
		var s = bodies.SceneOf((World3D)v.OwnWorld().O_);
		t.Append("nodes " + s.count + ", suns " + s.suns.Count + ", lamps " + s.lamps.Count + ", swarms " + s.swarms.Count + ", eye " + (v.Eye == null ? "none" : v.Eye.global_position.ToString()));
		if (v.Eye != null)
		{
			var look = Look(v.Eye, (float)c.w / c.h);
			Planes(look.both);
			int all = 0, on = 0, inside = 0, seen = 0;
			foreach (var r in bodies.root.GetComponentsInChildren<U.MeshRenderer>(true))
			{
				all++;
				if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
				on++;
				bool ok = U.GeometryUtility.TestPlanesAABB(planes, r.bounds);
				if (ok) inside++;
				if (r.isVisible) seen++;
				if (r.name == "Ocean") t.Append(" | Ocean " + r.bounds + " inside " + ok + " seen " + r.isVisible + " queue " + r.sharedMaterial.renderQueue + " layer " + r.gameObject.layer);
			}
			t.Append(" | renderers " + all + ", on " + on + ", inside " + inside + ", seen " + seen);
		}
		return t.ToString();
	}

	// ------------------------------------------------ one viewport
	Canvas Of(Viewport v) { if (!canvases.TryGetValue(v, out var c)) canvases[v] = c = new Canvas(); return c; }
	static U.RenderTexture Make(int w, int h, GraphicsFormat color, GraphicsFormat depth, int samples, string name)
	{
		var d = new U.RenderTextureDescriptor(w, h, color, depth) { msaaSamples = samples, bindMS = samples > 1 && color == GraphicsFormat.None, useMipMap = false, sRGB = false };
		var t = new U.RenderTexture(d) { name = name, hideFlags = U.HideFlags.HideAndDontSave, filterMode = color == GraphicsFormat.R32_SFloat ? U.FilterMode.Point : U.FilterMode.Bilinear, wrapMode = U.TextureWrapMode.Clamp };
		t.Create();
		return t;
	}
	Canvas Ready(Viewport v, bool film)
	{
		var c = Of(v);
		var s = v.PixelSize;
		int W = Math.Max(2, (int)s.x), H = Math.Max(2, (int)s.y);
		float k = Math.Max(.25f, Math.Min(1, v.scaling_3d_scale.S));
		int w = Math.Max(2, (int)(W * k)), h = Math.Max(2, (int)(H * k)), samples = v.msaa_3d.I <= 0 ? 1 : v.msaa_3d.I == 1 ? 2 : 4;
		bool cover = v.transparent_bg.Ok;
		if (c.w != w || c.h != h || c.samples != samples || c.cover != cover || !c.depth) { foreach (var t in new[] { c.color, c.depth, c.deep, c.behind }) if (t) { t.Release(); Bodies.Drop(t); } c.color = c.depth = c.deep = c.behind = null; }
		if (c.W != W || c.H != H) { if (c.done) { c.done.Release(); Bodies.Drop(c.done); } c.done = null; }
		c.w = w; c.h = h; c.W = W; c.H = H; c.samples = samples; c.cover = cover;
		if (!c.color)
		{
			var f = cover ? GraphicsFormat.R16G16B16A16_SFloat : GraphicsFormat.B10G11R11_UFloatPack32;
			c.color = Make(w, h, f, GraphicsFormat.None, samples, "Color");
			c.depth = Make(w, h, GraphicsFormat.None, GraphicsFormat.D32_SFloat, samples, "Depth");
			if (film) c.deep = Make(w, h, GraphicsFormat.R32_SFloat, GraphicsFormat.None, 1, "Deep");
			if (film) c.behind = Make(w, h, f, GraphicsFormat.None, 1, "Behind");
		}
		if (film && !c.done) c.done = Make(W, H, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None, 1, "Done");
		return c;
	}
	void Blank(Viewport v)
	{
		var c = Ready(v, true);
		cmd.SetRenderTarget(c.done);
		cmd.ClearRenderTarget(false, true, new U.Color(.012f, .051f, .078f, 1));
	}
	static Environment AirOf(Viewport v, Camera3D eye)
	{
		if (eye.environment.O_ is Environment own) return own;
		var w = v.OwnWorld().O_;
		foreach (var e in WorldEnvironment.All) for (Node n = e.up; n != null; n = n.up) if (n is Viewport q) { if (q.OwnWorld().O_ == w) return e.environment.O_ as Environment; break; }
		return null;
	}
	void Paint(Viewport v, Scene s, bool film)
	{
		var c = Ready(v, film);
		var eye = v.Eye;
		var l = Look(eye, (float)c.w / c.h);
		var air = AirOf(v, eye) ?? new Environment();
		int mask = Bodies.Mask(s, eye.cull_mask.I);
		var found = Cull(l, mask);
		Lamps(s, l);
		Air(air, l, s.main && film);
		Use(l, c.w, c.h, !film);
		Planes(l.both);

		// Depth first: every pixel is then lit once.
		cmd.SetRenderTarget(c.depth, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.ClearRenderTarget(true, false, U.Color.clear, 1);
		Renderers(found, l, depthTag, 0, 2500, 1, SortingCriteria.CommonOpaque);
		Swarms(s, mask, 1, true, false);
		bool corners = false;
		if (film)
		{
			Keep(c);
			corners = air.ssao_enabled.Ok;
			if (corners) Corners(c, air);
		}
		cmd.SetGlobalVector(cornerMore, corners ? new V4(1, air.ssao_light_affect.S, air.ssao_ao_channel_affect.S) : V4.zero);
		if (!corners) cmd.SetGlobalTexture(corner, U.Texture2D.whiteTexture);

		Target(c, RenderBufferLoadAction.DontCare, RenderBufferLoadAction.Load);
		var ground = air.background_mode.I == Environment.BG_COLOR ? Dress.Light(air.background_color, air.background_color.W_) : new V4(.0009f, .004f, .0069f, 1);
		cmd.ClearRenderTarget(false, true, new U.Color(ground.x, ground.y, ground.z, c.cover ? ground.w : 1));
		Renderers(found, l, colorTag, 0, 2500, 1, SortingCriteria.CommonOpaque);
		Swarms(s, mask, 1, false, false);
		if (air.background_mode.I == Environment.BG_SKY) { Heaven(air); Full(sky, 0); }
		if (film)
		{
			// Water and glass see what lies behind them.
			if (s.main) { Settle(c); cmd.SetGlobalTexture(behind_, c.behind); Target(c, RenderBufferLoadAction.Load, RenderBufferLoadAction.Load); }
			Renderers(found, l, colorTag, 2501, 2700, 1, SortingCriteria.CommonTransparent);
		}
		Renderers(found, l, colorTag, 2701, 3300, 1, SortingCriteria.CommonTransparent);
		Swarms(s, mask, 1, false, true);
		if (film) Renderers(found, l, colorTag, 3301, 5000, 1, SortingCriteria.CommonTransparent);
		if (film) Film(c, air);
		objects += s.count;
	}
	/// <summary>Finished colours so far, one value per pixel.</summary>
	void Settle(Canvas c) { if (c.samples > 1) cmd.ResolveAntiAliasedSurface(c.color, c.behind); else cmd.CopyTexture(c.color, c.behind); }
	void Target(Canvas c, RenderBufferLoadAction color, RenderBufferLoadAction depth)
	{
		cmd.SetRenderTarget(c.color, color, RenderBufferStoreAction.Store, c.depth, depth, RenderBufferStoreAction.Store);
		cmd.SetViewport(new U.Rect(0, 0, c.w, c.h));
	}
	/// <summary>Depth of the solid things as a plain picture.</summary>
	void Keep(Canvas c)
	{
		cmd.SetRenderTarget(c.deep, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.SetGlobalTexture(raw, c.depth, RenderTextureSubElement.Depth);
		cmd.SetGlobalInt("_Samples", c.samples);
		if (c.samples > 1) cmd.EnableShaderKeyword("MANY"); else cmd.DisableShaderKeyword("MANY");
		Full(picture, DEPTH);
		cmd.SetGlobalTexture(deep_, c.deep);
	}
	void Air(Environment e, in Lens l, bool fresh)
	{
		long from = e.ambient_light_source.I, shine = e.reflected_light_source.I;
		bool dome = e.sky.O_ is Sky k && k.sky_material.Ok, heaven = dome && e.background_mode.I == Environment.BG_SKY;
		// Under water the background is a plain colour, but the light still falls in from the sky.
		bool skyLight = dome && (from == Environment.AMBIENT_SOURCE_SKY || heaven && from == Environment.AMBIENT_SOURCE_BG);
		if (!skyCube)
		{
			skyCube = new U.RenderTexture(128, 128, 0, GraphicsFormat.B10G11R11_UFloatPack32) { dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, filterMode = U.FilterMode.Trilinear, hideFlags = U.HideFlags.HideAndDontSave };
			domeCube = new U.RenderTexture(16, 16, 0, GraphicsFormat.B10G11R11_UFloatPack32) { dimension = TextureDimension.Cube, filterMode = U.FilterMode.Bilinear, hideFlags = U.HideFlags.HideAndDontSave };
			skyCube.Create(); domeCube.Create();
		}
		if ((heaven || skyLight) && fresh && (Engine.Clock >= cubeDue || cubeOf != e))
		{
			cubeDue = Engine.Clock + .1;
			cubeOf = e;
			Heaven(e);
			for (int i = 0; i < 6; i++) { cmd.SetRenderTarget(skyCube, 0, (U.CubemapFace)i); cmd.SetGlobalInt(face_, i); Full(sky, 1); }
			cmd.GenerateMips(skyCube);
			cmd.SetGlobalTexture("_SkyCube", skyCube);
			for (int i = 0; i < 6; i++) { cmd.SetRenderTarget(domeCube, 0, (U.CubemapFace)i); cmd.SetGlobalInt(face_, i); Full(sky, 2); }
		}
		cmd.SetGlobalTexture("_SkyCube", skyCube);
		cmd.SetGlobalTexture("_DomeCube", domeCube);
		var plain = from == Environment.AMBIENT_SOURCE_DISABLED ? V4.zero : Dress.Light(e.ambient_light_color, 1) * e.ambient_light_energy.S;
		if (from == Environment.AMBIENT_SOURCE_BG && e.background_mode.I == Environment.BG_COLOR) plain = Dress.Light(e.background_color, 1);
		cmd.SetGlobalVector("_Dome", new V4(plain.x, plain.y, plain.z, e.background_energy_multiplier.S));
		cmd.SetGlobalVector("_DomeMix", new V4(skyLight ? e.ambient_light_sky_contribution.S : 0, heaven && shine != Environment.REFLECTION_SOURCE_DISABLED || skyLight && shine == Environment.REFLECTION_SOURCE_SKY ? 1 : 0));
		var fog = Dress.Light(e.fog_light_color, 1) * e.fog_light_energy.S;
		cmd.SetGlobalVector("_Fog", new V4(fog.x, fog.y, fog.z, e.fog_enabled.Ok ? e.fog_density.S : 0));
		cmd.SetGlobalVector("_FogMore", new V4(heaven ? e.fog_aerial_perspective.S : 0, l.near, l.far));
	}
	/// <summary>Colours of the sky as the game set them.</summary>
	void Heaven(Environment e)
	{
		var m = (ShaderMaterial)((Sky)e.sky.O_).sky_material.O_;
		foreach (var p in m.Values)
		{
			int id = Dress.Id(p.Key);
			if (p.Value.O_ is Texture t) sky.SetTexture(id, Shelf.Of(t));
			else if (p.Value.K_ == Var.VEC3 || p.Value.K_ == Var.VEC4) sky.SetVector(id, new V4(p.Value.X_, p.Value.Y_, p.Value.Z_, p.Value.W_));
			else if (p.Value.K_ != Var.NIL) sky.SetFloat(id, p.Value.S);
		}
	}
	void Corners(Canvas c, Environment e)
	{
		int w = Math.Max(1, c.w / 2), h = Math.Max(1, c.h / 2);
		cmd.GetTemporaryRT(cornerA, w, h, 0, U.FilterMode.Bilinear, GraphicsFormat.R16G16_SFloat);
		cmd.GetTemporaryRT(cornerB, w, h, 0, U.FilterMode.Bilinear, GraphicsFormat.R16G16_SFloat);
		cmd.SetGlobalVector("_CornerLook", new V4(e.ssao_radius.S, e.ssao_intensity.S, e.ssao_power.S, e.ssao_detail.S));
		cmd.SetGlobalInt("_CornerTaps", new[] { 6, 8, 12, 18 }[Math.Max(0, Math.Min(3, (int)RenderingServer.AoQuality))]);
		cmd.SetRenderTarget(cornerA, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		Full(picture, CORNER);
		cmd.SetRenderTarget(cornerB, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.SetGlobalTexture(from_, cornerA);
		cmd.SetGlobalVector("_Step", new V4(1f / w, 0));
		Full(picture, SMOOTH);
		cmd.SetRenderTarget(cornerA, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.SetGlobalTexture(from_, cornerB);
		cmd.SetGlobalVector("_Step", new V4(0, 1f / h));
		Full(picture, SMOOTH);
		cmd.SetGlobalTexture(corner, cornerA);
	}
	void Film(Canvas c, Environment e)
	{
		Settle(c);
		bool shines = e.glow_enabled.Ok && e.glow_intensity.R > 0;
		float exposure = e.tonemap_exposure.S;
		void To(int id, int w, int h, bool clear) { cmd.SetRenderTarget(id, clear ? RenderBufferLoadAction.DontCare : RenderBufferLoadAction.Load, RenderBufferStoreAction.Store); if (clear) cmd.ClearRenderTarget(false, true, U.Color.black); cmd.SetGlobalVector(size_, new V4(w, h, 1f / w, 1f / h)); }
		if (shines)
		{
			int w = c.w, h = c.h;
			var ws = new int[5]; var hs = new int[5];
			for (int i = 0; i < 5; i++)
			{
				w = Math.Max(1, w / 2); h = Math.Max(1, h / 2);
				ws[i] = w; hs[i] = h;
				cmd.GetTemporaryRT(glow[i], w, h, 0, U.FilterMode.Bilinear, GraphicsFormat.B10G11R11_UFloatPack32);
				To(glow[i], w, h, true);
				cmd.SetGlobalTexture(from_, i == 0 ? new RenderTargetIdentifier(c.behind) : new RenderTargetIdentifier(glow[i - 1]));
				if (i == 0) cmd.SetGlobalVector("_Bright", new V4(exposure, e.glow_hdr_threshold.S, e.glow_hdr_scale.S, e.glow_bloom.S));
				Full(picture, i == 0 ? BRIGHT : DOWN);
			}
			float strength = e.glow_strength.S;
			for (int i = 3; i >= 0; i--)
			{
				// The third and the fifth step carry the glow, as in the first version of the game.
				To(glow[i], ws[i], hs[i], i != 2);
				cmd.SetGlobalTexture(from_, glow[i + 1]);
				cmd.SetGlobalFloat("_Share", i == 3 ? strength * strength : 1);
				Full(picture, UP);
			}
			cmd.SetGlobalTexture("_Glow", glow[0]);
		}
		else cmd.SetGlobalTexture("_Glow", U.Texture2D.blackTexture);
		cmd.SetRenderTarget(c.done, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
		cmd.SetGlobalTexture(from_, c.behind);
		cmd.SetGlobalVector("_Film", new V4(exposure, shines ? e.glow_intensity.S : 0, e.tonemap_mode.I == Environment.TONE_MAPPER_LINEAR ? 0 : 1, c.cover ? 1 : 0));
		bool adjust = e.adjustment_enabled.Ok;
		cmd.SetGlobalVector("_Adjust", adjust ? new V4(e.adjustment_brightness.S, e.adjustment_contrast.S, e.adjustment_saturation.S) : new V4(1, 1, 1));
		Full(picture, FILM);
		if (shines) foreach (var g in glow) cmd.ReleaseTemporaryRT(g);
	}
}
}
