using System;
using System.Collections.Generic;
using TidesRuntime;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Finds the imported pictures and keeps the shaders.</summary>
public static class Shelf
{
	static readonly Dictionary<string, U.Texture> pictures = new Dictionary<string, U.Texture>();
	static readonly Dictionary<string, U.Shader> shaders = new Dictionary<string, U.Shader>();
	/// <summary>res://assets/world/sea.png lies in Resources/assets/world/sea.</summary>
	public static string Key(string path) { int from = path.StartsWith("res://", StringComparison.Ordinal) ? 6 : 0, dot = path.LastIndexOf('.'); return path.Substring(from, dot - from); }
	public static U.Texture Picture(string path)
	{
		if (string.IsNullOrEmpty(path)) return null;
		if (pictures.TryGetValue(path, out var t) && t) return t;
		t = U.Resources.Load<U.Texture>(Key(path));
		if (!t) U.Debug.LogError("No picture " + path);
		return pictures[path] = t;
	}
	public static U.Texture Of(Texture t)
	{
		if (t == null) return null;
		if (t is ViewportTexture v) return Stage.At is Bodies b ? b.PictureOf(v.of) : null;
		if (t.body is U.Texture ready && ready) return ready;
		var u = Picture(t.resource_path.Str);
		t.body = u;
		return u;
	}
	public static U.Shader Program(string name)
	{
		if (shaders.TryGetValue(name, out var s) && s) return s;
		s = U.Shader.Find("Tides/" + name);
		if (!s) U.Debug.LogError("No shader " + name);
		return shaders[name] = s;
	}
}

/// <summary>Unity materials of one material of the game: plain, for many copies, and for meshes with bones.</summary>
public sealed class Dress
{
	public const int PLAIN = 0, CROWD = 1, BONES = 2;
	static readonly Dictionary<string, int> ids = new Dictionary<string, int>();
	static readonly HashSet<string> colors = new HashSet<string>();
	static readonly int cull = U.Shader.PropertyToID("_Cull"), src = U.Shader.PropertyToID("_Src"), dst = U.Shader.PropertyToID("_Dst"), write = U.Shader.PropertyToID("_Write"), test = U.Shader.PropertyToID("_Test"),
		color = U.Shader.PropertyToID("albedo_color"), glow = U.Shader.PropertyToID("shine"), uv = U.Shader.PropertyToID("uv1"), traits = U.Shader.PropertyToID("traits"), look = U.Shader.PropertyToID("look");
	readonly Material of;
	readonly U.Material[] made = new U.Material[3];
	/// <summary>True when light passes: such surfaces are drawn after everything solid and cast no shadow.</summary>
	public bool Clear { get; private set; }
	/// <summary>Drawn in the pass for solid things.</summary>
	public bool Water { get; private set; }
	bool old;

	Dress(Material m) { of = m; Sort(); }
	~Dress() { foreach (var m in made) Attic.Leave(m); }
	public static Dress For(Material m) => m == null ? null : m.body as Dress ?? (Dress)(m.body = new Dress(m));
	static readonly List<(U.Material, int, ViewportTexture)> live = new List<(U.Material, int, ViewportTexture)>();
	/// <summary>Pictures of small viewports are made anew when their size changes, so materials ask again every frame.</summary>
	public static void Mirrors()
	{
		for (int i = live.Count - 1; i >= 0; i--)
		{
			var (m, id, t) = live[i];
			if (!m) { live.RemoveAt(i); continue; }
			var now = Shelf.Of(t);
			if (m.GetTexture(id) != now) m.SetTexture(id, now);
		}
	}
	public static int Id(string name) { if (!ids.TryGetValue(name, out var i)) ids[name] = i = U.Shader.PropertyToID(name); return i; }

	string Name()
	{
		if (of is ShaderMaterial s) { var p = s.shader.O_ as Resource; return p == null ? "Plain" : Title(p.resource_path.Str); }
		return "Plain";
	}
	static string Title(string path)
	{
		int a = path.LastIndexOf('/') + 1, b = path.LastIndexOf('.');
		return char.ToUpperInvariant(path[a]) + path.Substring(a + 1, b - a - 1);
	}
	void Sort()
	{
		if (of is BaseMaterial3D b) { Clear = b.transparency.I == BaseMaterial3D.TRANSPARENCY_ALPHA || b.blend_mode.I != 0; return; }
		var n = Name();
		Water = n == "Water";
		Clear = Water || n == "Puff" || n == "Flare" || n == "Flame" || n == "Outline";
	}
	public U.Material Of(int kind)
	{
		var m = made[kind];
		if (m) return m;
		m = made[kind] = Attic.Keep(new U.Material(Shelf.Program(Name())));
		if (kind == CROWD) m.EnableKeyword("CROWD");
		if (kind == BONES) m.EnableKeyword("BONES");
		if (of is ShaderMaterial s) { Defaults.Give(m, Name()); foreach (var p in s.Values) Set(m, p.Key, p.Value); Order(m); }
		else Plain(m, (BaseMaterial3D)of);
		return m;
	}
	public void Changed(string key, in Var v)
	{
		if (key == "next_pass") return;
		if (of is ShaderMaterial)
		{
			if (key == "shader") { for (int i = 0; i < 3; i++) { Attic.Leave(made[i]); made[i] = null; } Sort(); return; }
			foreach (var m in made) if (m) { if (key == "render_priority") Order(m); else Set(m, key, v); }
			return;
		}
		if (old) return;
		old = true;
		Late.Add(Again);
	}
	/// <summary>Many properties change together, so the switches are set once.</summary>
	public void Again()
	{
		if (!old) return;
		old = false;
		Sort();
		foreach (var m in made) if (m) Plain(m, (BaseMaterial3D)of);
	}
	void Order(U.Material m)
	{
		int p = (int)of.render_priority.I;
		if (Clear && !Water) m.renderQueue = (Name() == "Outline" ? 3400 : 3000) + p;
	}
	static void Set(U.Material m, string key, in Var v)
	{
		int id = Id(key);
		if (v.O_ is ViewportTexture q) { live.RemoveAll(e => e.Item1 == m && e.Item2 == id); live.Add((m, id, q)); }
		if (v.O_ is Texture t) { m.SetTexture(id, Shelf.Of(t)); return; }
		switch (v.K_)
		{
			case Var.BOOL: case Var.INT: case Var.FLOAT: m.SetFloat(id, v.S); break;
			case Var.VEC2: case Var.VEC2I: m.SetVector(id, new U.Vector4(v.X_, v.Y_)); break;
			case Var.VEC3: case Var.VEC3I: m.SetVector(id, new U.Vector4(v.X_, v.Y_, v.Z_)); break;
			case Var.VEC4: case Var.COLOR: m.SetVector(id, new U.Vector4(v.X_, v.Y_, v.Z_, v.W_)); break;
			case Var.NIL: break;
			default: U.Debug.LogError("Shader value " + key + " has kind " + v.K_); break;
		}
	}
	internal static U.Vector4 Light(in Var c, float w) => new U.Vector4(Color.ToLinear(c.X_), Color.ToLinear(c.Y_), Color.ToLinear(c.Z_), w);
	void Plain(U.Material m, BaseMaterial3D b)
	{
		bool clear = Clear, add = b.blend_mode.I == BaseMaterial3D.BLEND_MODE_ADD;
		m.SetVector(color, Light(b.albedo_color, b.albedo_color.W_));
		float k = b.emission_enabled.Ok ? b.emission_energy_multiplier.S : 0;
		var e = Light(b.emission, 0);
		m.SetVector(glow, new U.Vector4(e.x * k, e.y * k, e.z * k, add ? 1 : 0));
		m.SetVector(uv, new U.Vector4(b.uv1_scale.X_, b.uv1_scale.Y_, b.uv1_offset.X_, b.uv1_offset.Y_));
		m.SetVector(traits, new U.Vector4(b.roughness.S, b.metallic.S, b.metallic_specular.S, b.normal_enabled.Ok ? b.normal_scale.S : 0));
		bool maps = b.albedo_texture.Ok || b.normal_texture.Ok || b.roughness_texture.Ok;
		m.SetVector(look, new U.Vector4(b.shading_mode.I == 0 ? 1 : 0, !b.vertex_color_use_as_albedo.Ok ? 0 : b.vertex_color_is_srgb.Ok ? 2 : 1, b.disable_fog.Ok ? 1 : 0, maps ? 1 : 0));
		if (maps)
		{
			m.SetTexture(Id("albedo_texture"), Shelf.Of(b.albedo_texture.O_ as Texture) ?? U.Texture2D.whiteTexture);
			m.SetTexture(Id("normal_texture"), Shelf.Of(b.normal_texture.O_ as Texture) ?? U.Texture2D.grayTexture);
			m.SetTexture(Id("roughness_texture"), Shelf.Of(b.roughness_texture.O_ as Texture) ?? U.Texture2D.whiteTexture);
		}
		m.SetFloat(cull, b.cull_mode.I == 0 ? 2 : b.cull_mode.I == 1 ? 1 : 0);
		m.SetFloat(src, clear ? (float)U.Rendering.BlendMode.SrcAlpha : 1);
		m.SetFloat(dst, !clear ? 0 : add ? 1 : (float)U.Rendering.BlendMode.OneMinusSrcAlpha);
		m.SetFloat(write, clear ? 0 : 1);
		m.SetFloat(test, b.no_depth_test.Ok ? (float)U.Rendering.CompareFunction.Always : (float)U.Rendering.CompareFunction.LessEqual);
		m.renderQueue = clear ? 3000 + (int)b.render_priority.I : 2000;
		m.SetShaderPassEnabled("Depth", !clear);
	}
}
}
