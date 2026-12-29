using System;
using System.Collections.Generic;
using System.IO;

namespace TidesRuntime
{
public class Material : Resource
{
	/// <summary>Object of the drawing side.</summary>
	internal object body;
	Var order = 0, next;
	public Var render_priority { get => order; set { order = value; Told("render_priority", value); } }
	public Var next_pass { get => next; set { next = value; Told("next_pass", value); } }
	protected void Told(string key, in Var v) { if (body != null) Stage.At.MaterialChanged(this, key, v); }
	public override Var duplicate() { var m = (Material)MemberwiseClone(); m.body = null; m.Split(); return m; }
	protected virtual void Split() { }
}

public class Shader : Resource
{
	public Var code = "";
}

/// <summary>Material with its own shader program; parameters by name.</summary>
public class ShaderMaterial : Material, ISetAny
{
	Var program;
	internal Dictionary<string, Var> Values = new Dictionary<string, Var>();
	public Var shader { get => program; set { program = value; Told("shader", value); } }
	public Var set_shader_parameter(Var name, Var v) { var n = name.Str; Values[n] = v; Told(n, v); return default; }
	public Var get_shader_parameter(Var name) => Values.TryGetValue(name.Str, out var v) ? v : default;
	static string Cut(string n) => n.StartsWith("shader_parameter/", StringComparison.Ordinal) ? n.Substring(17) : n;
	public void SetAny(string name, in Var v) { set_shader_parameter(Cut(name), v); }
	public Var GetAny(string name) => get_shader_parameter(Cut(name));
	protected override void Split() { Values = new Dictionary<string, Var>(Values); }
}

public class BaseMaterial3D : Material
{
	public const long TRANSPARENCY_DISABLED = 0, TRANSPARENCY_ALPHA = 1, TRANSPARENCY_ALPHA_SCISSOR = 2, TRANSPARENCY_ALPHA_HASH = 3, TRANSPARENCY_ALPHA_DEPTH_PRE_PASS = 4,
		SHADING_MODE_UNSHADED = 0, SHADING_MODE_PER_PIXEL = 1, SHADING_MODE_PER_VERTEX = 2, CULL_BACK = 0, CULL_FRONT = 1, CULL_DISABLED = 2, BLEND_MODE_MIX = 0, BLEND_MODE_ADD = 1, BLEND_MODE_SUB = 2, BLEND_MODE_MUL = 3,
		TEXTURE_FILTER_NEAREST = 0, TEXTURE_FILTER_LINEAR = 1, TEXTURE_FILTER_NEAREST_WITH_MIPMAPS = 2, TEXTURE_FILTER_LINEAR_WITH_MIPMAPS = 3, TEXTURE_FILTER_NEAREST_WITH_MIPMAPS_ANISOTROPIC = 4, TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC = 5,
		BILLBOARD_DISABLED = 0, BILLBOARD_ENABLED = 1, BILLBOARD_FIXED_Y = 2, BILLBOARD_PARTICLES = 3, DEPTH_DRAW_OPAQUE_ONLY = 0, DEPTH_DRAW_ALWAYS = 1, DEPTH_DRAW_DISABLED = 2;
	Var _albedo_color = Color.WHITE, _albedo_texture, _metallic = 0.0, _metallic_specular = 0.5, _metallic_texture, _roughness = 1.0, _roughness_texture, _emission_enabled = false, _emission = Color.BLACK, _emission_energy_multiplier = 1.0, _emission_texture, _normal_enabled = false, _normal_scale = 1.0, _normal_texture, _transparency = 0, _blend_mode = 0, _cull_mode = 0, _shading_mode = 1, _depth_draw_mode = 0, _no_depth_test = false, _disable_receive_shadows = false, _disable_fog = false, _vertex_color_use_as_albedo = false, _vertex_color_is_srgb = false, _texture_filter = 3, _uv1_scale = Vector3.ONE, _uv1_offset = Vector3.ZERO, _uv1_triplanar = false, _uv1_triplanar_sharpness = 1.0, _billboard_mode = 0, _rim_enabled = false, _rim = 1.0, _rim_tint = 0.5, _clearcoat_enabled = false, _clearcoat = 1.0, _clearcoat_roughness = 0.5, _alpha_scissor_threshold = 0.5, _grow = false, _grow_amount = 0.0, _texture_repeat = true, _proximity_fade_enabled = false, _proximity_fade_distance = 1.0, _distance_fade_mode = 0, _distance_fade_min_distance = 0.0, _distance_fade_max_distance = 10.0;
	public Var albedo_color { get => _albedo_color; set { if (Var.Eq(_albedo_color, value)) return; _albedo_color = value; Told("albedo_color", value); } }
	public Var albedo_texture { get => _albedo_texture; set { if (Var.Eq(_albedo_texture, value)) return; _albedo_texture = value; Told("albedo_texture", value); } }
	public Var metallic { get => _metallic; set { if (Var.Eq(_metallic, value)) return; _metallic = value; Told("metallic", value); } }
	public Var metallic_specular { get => _metallic_specular; set { if (Var.Eq(_metallic_specular, value)) return; _metallic_specular = value; Told("metallic_specular", value); } }
	public Var metallic_texture { get => _metallic_texture; set { if (Var.Eq(_metallic_texture, value)) return; _metallic_texture = value; Told("metallic_texture", value); } }
	public Var roughness { get => _roughness; set { if (Var.Eq(_roughness, value)) return; _roughness = value; Told("roughness", value); } }
	public Var roughness_texture { get => _roughness_texture; set { if (Var.Eq(_roughness_texture, value)) return; _roughness_texture = value; Told("roughness_texture", value); } }
	public Var emission_enabled { get => _emission_enabled; set { if (Var.Eq(_emission_enabled, value)) return; _emission_enabled = value; Told("emission_enabled", value); } }
	public Var emission { get => _emission; set { if (Var.Eq(_emission, value)) return; _emission = value; Told("emission", value); } }
	public Var emission_energy_multiplier { get => _emission_energy_multiplier; set { if (Var.Eq(_emission_energy_multiplier, value)) return; _emission_energy_multiplier = value; Told("emission_energy_multiplier", value); } }
	public Var emission_texture { get => _emission_texture; set { if (Var.Eq(_emission_texture, value)) return; _emission_texture = value; Told("emission_texture", value); } }
	public Var normal_enabled { get => _normal_enabled; set { if (Var.Eq(_normal_enabled, value)) return; _normal_enabled = value; Told("normal_enabled", value); } }
	public Var normal_scale { get => _normal_scale; set { if (Var.Eq(_normal_scale, value)) return; _normal_scale = value; Told("normal_scale", value); } }
	public Var normal_texture { get => _normal_texture; set { if (Var.Eq(_normal_texture, value)) return; _normal_texture = value; Told("normal_texture", value); } }
	public Var transparency { get => _transparency; set { if (Var.Eq(_transparency, value)) return; _transparency = value; Told("transparency", value); } }
	public Var blend_mode { get => _blend_mode; set { if (Var.Eq(_blend_mode, value)) return; _blend_mode = value; Told("blend_mode", value); } }
	public Var cull_mode { get => _cull_mode; set { if (Var.Eq(_cull_mode, value)) return; _cull_mode = value; Told("cull_mode", value); } }
	public Var shading_mode { get => _shading_mode; set { if (Var.Eq(_shading_mode, value)) return; _shading_mode = value; Told("shading_mode", value); } }
	public Var depth_draw_mode { get => _depth_draw_mode; set { if (Var.Eq(_depth_draw_mode, value)) return; _depth_draw_mode = value; Told("depth_draw_mode", value); } }
	public Var no_depth_test { get => _no_depth_test; set { if (Var.Eq(_no_depth_test, value)) return; _no_depth_test = value; Told("no_depth_test", value); } }
	public Var disable_receive_shadows { get => _disable_receive_shadows; set { if (Var.Eq(_disable_receive_shadows, value)) return; _disable_receive_shadows = value; Told("disable_receive_shadows", value); } }
	public Var disable_fog { get => _disable_fog; set { if (Var.Eq(_disable_fog, value)) return; _disable_fog = value; Told("disable_fog", value); } }
	public Var vertex_color_use_as_albedo { get => _vertex_color_use_as_albedo; set { if (Var.Eq(_vertex_color_use_as_albedo, value)) return; _vertex_color_use_as_albedo = value; Told("vertex_color_use_as_albedo", value); } }
	public Var vertex_color_is_srgb { get => _vertex_color_is_srgb; set { if (Var.Eq(_vertex_color_is_srgb, value)) return; _vertex_color_is_srgb = value; Told("vertex_color_is_srgb", value); } }
	public Var texture_filter { get => _texture_filter; set { if (Var.Eq(_texture_filter, value)) return; _texture_filter = value; Told("texture_filter", value); } }
	public Var uv1_scale { get => _uv1_scale; set { if (Var.Eq(_uv1_scale, value)) return; _uv1_scale = value; Told("uv1_scale", value); } }
	public Var uv1_offset { get => _uv1_offset; set { if (Var.Eq(_uv1_offset, value)) return; _uv1_offset = value; Told("uv1_offset", value); } }
	public Var uv1_triplanar { get => _uv1_triplanar; set { if (Var.Eq(_uv1_triplanar, value)) return; _uv1_triplanar = value; Told("uv1_triplanar", value); } }
	public Var uv1_triplanar_sharpness { get => _uv1_triplanar_sharpness; set { if (Var.Eq(_uv1_triplanar_sharpness, value)) return; _uv1_triplanar_sharpness = value; Told("uv1_triplanar_sharpness", value); } }
	public Var billboard_mode { get => _billboard_mode; set { if (Var.Eq(_billboard_mode, value)) return; _billboard_mode = value; Told("billboard_mode", value); } }
	public Var rim_enabled { get => _rim_enabled; set { if (Var.Eq(_rim_enabled, value)) return; _rim_enabled = value; Told("rim_enabled", value); } }
	public Var rim { get => _rim; set { if (Var.Eq(_rim, value)) return; _rim = value; Told("rim", value); } }
	public Var rim_tint { get => _rim_tint; set { if (Var.Eq(_rim_tint, value)) return; _rim_tint = value; Told("rim_tint", value); } }
	public Var clearcoat_enabled { get => _clearcoat_enabled; set { if (Var.Eq(_clearcoat_enabled, value)) return; _clearcoat_enabled = value; Told("clearcoat_enabled", value); } }
	public Var clearcoat { get => _clearcoat; set { if (Var.Eq(_clearcoat, value)) return; _clearcoat = value; Told("clearcoat", value); } }
	public Var clearcoat_roughness { get => _clearcoat_roughness; set { if (Var.Eq(_clearcoat_roughness, value)) return; _clearcoat_roughness = value; Told("clearcoat_roughness", value); } }
	public Var alpha_scissor_threshold { get => _alpha_scissor_threshold; set { if (Var.Eq(_alpha_scissor_threshold, value)) return; _alpha_scissor_threshold = value; Told("alpha_scissor_threshold", value); } }
	public Var grow { get => _grow; set { if (Var.Eq(_grow, value)) return; _grow = value; Told("grow", value); } }
	public Var grow_amount { get => _grow_amount; set { if (Var.Eq(_grow_amount, value)) return; _grow_amount = value; Told("grow_amount", value); } }
	public Var texture_repeat { get => _texture_repeat; set { if (Var.Eq(_texture_repeat, value)) return; _texture_repeat = value; Told("texture_repeat", value); } }
	public Var proximity_fade_enabled { get => _proximity_fade_enabled; set { if (Var.Eq(_proximity_fade_enabled, value)) return; _proximity_fade_enabled = value; Told("proximity_fade_enabled", value); } }
	public Var proximity_fade_distance { get => _proximity_fade_distance; set { if (Var.Eq(_proximity_fade_distance, value)) return; _proximity_fade_distance = value; Told("proximity_fade_distance", value); } }
	public Var distance_fade_mode { get => _distance_fade_mode; set { if (Var.Eq(_distance_fade_mode, value)) return; _distance_fade_mode = value; Told("distance_fade_mode", value); } }
	public Var distance_fade_min_distance { get => _distance_fade_min_distance; set { if (Var.Eq(_distance_fade_min_distance, value)) return; _distance_fade_min_distance = value; Told("distance_fade_min_distance", value); } }
	public Var distance_fade_max_distance { get => _distance_fade_max_distance; set { if (Var.Eq(_distance_fade_max_distance, value)) return; _distance_fade_max_distance = value; Told("distance_fade_max_distance", value); } }
	internal static readonly string[] Names = { "albedo_color", "albedo_texture", "metallic", "metallic_specular", "metallic_texture", "roughness", "roughness_texture", "emission_enabled", "emission", "emission_energy_multiplier", "emission_texture", "normal_enabled", "normal_scale", "normal_texture", "transparency", "blend_mode", "cull_mode", "shading_mode", "depth_draw_mode", "no_depth_test", "disable_receive_shadows", "disable_fog", "vertex_color_use_as_albedo", "vertex_color_is_srgb", "texture_filter", "uv1_scale", "uv1_offset", "uv1_triplanar", "uv1_triplanar_sharpness", "billboard_mode", "rim_enabled", "rim", "rim_tint", "clearcoat_enabled", "clearcoat", "clearcoat_roughness", "alpha_scissor_threshold", "grow", "grow_amount", "texture_repeat", "proximity_fade_enabled", "proximity_fade_distance", "distance_fade_mode", "distance_fade_min_distance", "distance_fade_max_distance" };
}
public class StandardMaterial3D : BaseMaterial3D { }

// ------------------------------------------------ pictures
public class Texture : Resource
{
	internal object body;
}
public class Texture2D : Texture
{
	protected int w, h;
	protected virtual void Need() { }
	public Var get_width() { Need(); return w; }
	public Var get_height() { Need(); return h; }
	public Var get_size() { Need(); return Var.V2(w, h); }
	public virtual Var get_image() => default;
}
/// <summary>Picture from a file; the drawing side loads it when first used.</summary>
public class FileTexture : Texture2D
{
	bool known;
	protected override void Need()
	{
		if (known) return;
		known = true;
		if (Loader.SizeOf != null) (w, h) = Loader.SizeOf(resource_path.Str);
		else Picture.Size(Files.Bytes(resource_path.Str), out w, out h);
	}
}
public class Texture2DArray : Texture { }
public class ViewportTexture : Texture2D
{
	internal Viewport of;
	protected override void Need() { var s = of.PixelSize; w = (int)s.x; h = (int)s.y; }
	public override Var get_image() => Stage.At.Snapshot(of);
}

/// <summary>Pixels in memory, four bytes each, top row first.</summary>
public class Image : Resource
{
	public const long FORMAT_L8 = 0, FORMAT_RGB8 = 4, FORMAT_RGBA8 = 5;
	public static Func<Image, byte[]> ToPng = i => null;
	public static Func<byte[], Image> FromFile = b => null;
	internal int w, h;
	internal byte[] rgba;
	public Image() { }
	public Image(int width, int height, byte[] pixels) { w = width; h = height; rgba = pixels; }
	public byte[] Pixels() => rgba;
	public Var get_width() => w;
	public Var get_height() => h;
	public Var get_size() => Var.V2i(w, h);
	public Var is_empty() => rgba == null || w == 0;
	public Var get_pixel(Var x, Var y) { long k = (y.I * w + x.I) * 4; return Var.Col(rgba[k] / 255f, rgba[k + 1] / 255f, rgba[k + 2] / 255f, rgba[k + 3] / 255f); }
	public Var get_pixelv(Var p) => get_pixel((long)p.X_, (long)p.Y_);
	public Var save_png(Var path) { var b = ToPng(this); return b != null && Files.Store(path.Str, b) ? 0 : 1; }
	public Var resize(Var nw, Var nh) => resize(nw, nh, 1);
	public Var resize(Var nw, Var nh, Var how)
	{
		int a = (int)nw.I, b = (int)nh.I;
		var r = new byte[a * b * 4];
		for (int y = 0; y < b; y++) for (int x = 0; x < a; x++)
		{
			int x0 = x * w / a, x1 = Math.Max(x0 + 1, (x + 1) * w / a), y0 = y * h / b, y1 = Math.Max(y0 + 1, (y + 1) * h / b);
			for (int c = 0; c < 4; c++) { long s = 0; for (int v = y0; v < y1; v++) for (int u = x0; u < x1; u++) s += rgba[(v * w + u) * 4 + c]; r[(y * a + x) * 4 + c] = (byte)(s / ((x1 - x0) * (y1 - y0))); }
		}
		w = a; h = b; rgba = r;
		return default;
	}
	public Var get_region(Var box)
	{
		int x = (int)box.X_, y = (int)box.Y_, a = (int)box.Z_, b = (int)box.W_;
		var r = new byte[a * b * 4];
		for (int j = 0; j < b; j++) Buffer.BlockCopy(rgba, ((y + j) * w + x) * 4, r, j * a * 4, a * 4);
		return new Image(a, b, r);
	}
	public Var convert(Var f) => default;
	public Var get_format() => FORMAT_RGBA8;
	public static Var load_from_file(Var path) { var b = Files.Bytes(path.Str); return b == null ? null : FromFile(b); }
}

public static class Picture
{
	/// <summary>Reads width and height from a PNG or JPEG header.</summary>
	public static void Size(byte[] b, out int w, out int h)
	{
		w = h = 0;
		if (b == null || b.Length < 32) return;
		if (b[0] == 0x89) { w = b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]; h = b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]; return; }
		if (b[0] != 0xFF) return;
		for (int i = 2; i + 9 < b.Length;)
		{
			if (b[i] != 0xFF) { i++; continue; }
			int m = b[i + 1];
			if (m >= 0xC0 && m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC) { h = b[i + 5] << 8 | b[i + 6]; w = b[i + 7] << 8 | b[i + 8]; return; }
			i += 2 + (b[i + 2] << 8 | b[i + 3]);
		}
	}
}

// ------------------------------------------------ models and loading
/// <summary>Model file: a flat list of named meshes.</summary>
public class PackedScene : Resource
{
	internal readonly List<MeshInstance3D> Nodes = new List<MeshInstance3D>();
	public Var instantiate()
	{
		var r = new Node3D { name = Path.GetFileNameWithoutExtension(resource_path.Str) };
		foreach (var n in Nodes) r.add_child(n.duplicate());
		return r;
	}
	public Var get_state() => new SceneState { of = this };
	public Var can_instantiate() => true;
}
public class SceneState : RefCounted
{
	internal PackedScene of;
	public Var get_node_count() => of.Nodes.Count;
	public Var get_node_name(Var i) => of.Nodes[(int)i.I].name;
	public Var get_node_property_count(Var i) => 2;
	public Var get_node_property_name(Var i, Var j) => j.I == 0 ? "mesh" : "transform";
	public Var get_node_property_value(Var i, Var j) => j.I == 0 ? of.Nodes[(int)i.I].mesh : of.Nodes[(int)i.I].transform;
}

/// <summary>Finds pictures, models, fonts, sounds and shaders by path.</summary>
public static class Loader
{
	static readonly Dictionary<string, Var> cache = new Dictionary<string, Var>();
	/// <summary>True when the drawing side has the shader.</summary>
	public static Func<string, bool> HasShader = p => true;
	/// <summary>Pictures and sounds that the drawing side keeps itself: is there one, and how big is it.</summary>
	public static Func<string, bool> Imported;
	public static Func<string, (int, int)> SizeOf;
	static bool Exists(string p)
	{
		if (p.EndsWith(".shader", StringComparison.Ordinal)) return HasShader(p);
		if (Imported != null && (p.EndsWith(".png", StringComparison.Ordinal) || p.EndsWith(".jpg", StringComparison.Ordinal) || p.EndsWith(".ogg", StringComparison.Ordinal))) return Imported(p);
		return File.Exists(Files.Real(p));
	}
	public static void Install() { ResourceLoader.Source = Load; ResourceLoader.Known = Exists; }
	static Var Load(string p)
	{
		lock (cache)
		{
			if (cache.TryGetValue(p, out var v)) return v;
			if (!Exists(p)) { G.Fault("No file " + p); return default; }
			v = Make(p, Path.GetExtension(p).ToLowerInvariant());
			if (v.O_ is Resource r) r.resource_path = p;
			cache[p] = v;
			return v;
		}
	}
	static Var Make(string p, string ext)
	{
		switch (ext)
		{
			case ".shader": return new Shader();
			case ".glb": return Glb.Read(Files.Bytes(p));
			case ".ttf": return new FontFile(Files.Bytes(p));
			case ".ogg": return new AudioStreamOggVorbis();
			case ".wav": return AudioStreamWAV.load_from_file(p);
			case ".png": case ".jpg": return Path.GetFileName(p).StartsWith("matter_", StringComparison.Ordinal) ? (Var)new Texture2DArray() : new FileTexture();
		}
		G.Fault("Unknown kind of file " + p);
		return default;
	}
}

/// <summary>Reader for binary glTF files.</summary>
public static class Glb
{
	public static Var Read(byte[] b)
	{
		int n = BitConverter.ToInt32(b, 12), bin = 20 + n + 8;
		var j = (Dict)JSON.parse_string(System.Text.Encoding.UTF8.GetString(b, 20, n)).O_;
		Seq L(Dict d, string k) => d.Has(k) ? d.Get(k).List : new Arr();
		var views = L(j, "bufferViews");
		var reads = L(j, "accessors");
		float[] Floats(long a, out int width)
		{
			var c = reads.At((int)a).Map;
			var v = views.At((int)c.Get("bufferView").I).Map;
			long at = bin + v.Get("byteOffset", 0).I + c.Get("byteOffset", 0).I, kind = c.Get("componentType").I;
			var t = c.Get("type").Str;
			width = t == "SCALAR" ? 1 : t[3] - '0';
			int count = (int)c.Get("count").I, size = kind == 5126 || kind == 5125 ? 4 : kind == 5123 || kind == 5122 ? 2 : 1, step = (int)v.Get("byteStride", size * width).I;
			var r = new float[count * width];
			if (kind == 5126 && step == size * width) { Buffer.BlockCopy(b, (int)at, r, 0, r.Length * 4); return r; }
			for (int i = 0; i < count; i++) for (int k = 0; k < width; k++)
			{
				int q = (int)at + i * step + k * size;
				r[i * width + k] = kind == 5126 ? BitConverter.ToSingle(b, q) : kind == 5125 ? BitConverter.ToUInt32(b, q) : kind == 5123 ? BitConverter.ToUInt16(b, q) : b[q];
				if (c.Get("normalized", false).Ok) r[i * width + k] /= kind == 5123 ? 65535f : 255f;
			}
			return r;
		}
		int[] Whole(long a) { var f = Floats(a, out _); var r = new int[f.Length]; for (int i = 0; i < r.Length; i++) r[i] = (int)f[i]; return r; }
		F3[] Three(float[] f) { var r = new F3[f.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = new F3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return r; }
		F2[] Two(float[] f) { var r = new F2[f.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new F2(f[i * 2], f[i * 2 + 1]); return r; }

		var mats = new List<Var>();
		foreach (var o in new Walk(L(j, "materials")))
		{
			var d = o.Map;
			var m = new StandardMaterial3D { resource_name = d.Get("name", "") };
			var p = d.Get("pbrMetallicRoughness", new Dict()).Map;
			var c = p.Has("baseColorFactor") ? p.Get("baseColorFactor").List : null;
			if (c != null) m.albedo_color = Var.Col(Color.ToSrgb(c.At(0).S), Color.ToSrgb(c.At(1).S), Color.ToSrgb(c.At(2).S), c.At(3).S);
			m.metallic = p.Get("metallicFactor", 1.0).R;
			m.roughness = p.Get("roughnessFactor", 1.0).R;
			if (d.Get("doubleSided", false).Ok) m.cull_mode = BaseMaterial3D.CULL_DISABLED;
			if (d.Has("emissiveFactor"))
			{
				var e = d.Get("emissiveFactor").List;
				m.emission_enabled = true;
				m.emission = Var.Col(Color.ToSrgb(e.At(0).S), Color.ToSrgb(e.At(1).S), Color.ToSrgb(e.At(2).S));
				var more = d.Get("extensions", new Dict()).Map.Get("KHR_materials_emissive_strength", new Dict()).Map;
				m.emission_energy_multiplier = more.Get("emissiveStrength", 1.0).R;
			}
			if (d.Get("alphaMode", "OPAQUE").Str == "BLEND") m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA;
			mats.Add(m);
		}
		var meshes = new List<Var>();
		foreach (var o in new Walk(L(j, "meshes")))
		{
			var mesh = new ArrayMesh { resource_name = o.Map.Get("name", "") };
			foreach (var q in new Walk(o.Map.Get("primitives").List))
			{
				var a = q.Map.Get("attributes").Map;
				var s = new Surface { points = Three(Floats(a.Get("POSITION").I, out _)) };
				s.count = s.points.Length;
				if (a.Has("NORMAL")) s.normals = Three(Floats(a.Get("NORMAL").I, out _));
				if (a.Has("TEXCOORD_0")) s.uv = Two(Floats(a.Get("TEXCOORD_0").I, out _));
				if (a.Has("TEXCOORD_1")) s.uv2 = Two(Floats(a.Get("TEXCOORD_1").I, out _));
				if (a.Has("TANGENT")) { var f = Floats(a.Get("TANGENT").I, out _); s.tangents = new F4[f.Length / 4]; for (int i = 0; i < s.tangents.Length; i++) s.tangents[i] = new F4(f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3]); }
				if (a.Has("COLOR_0"))
				{
					var f = Floats(a.Get("COLOR_0").I, out int w);
					s.colors = new F4[f.Length / w];
					for (int i = 0; i < s.colors.Length; i++) s.colors[i] = new F4(f[i * w], f[i * w + 1], f[i * w + 2], w > 3 ? f[i * w + 3] : 1);
				}
				// The file lists triangles counter-clockwise, the rules clockwise.
				int[] x;
				if (q.Map.Has("indices")) x = Whole(q.Map.Get("indices").I);
				else { x = new int[s.count]; for (int i = 0; i < x.Length; i++) x[i] = i; }
				for (int i = 0; i + 2 < x.Length; i += 3) { int t = x[i]; x[i] = x[i + 2]; x[i + 2] = t; }
				s.index = x;
				s.corners = x.Length;
				if (q.Map.Has("material")) s.material = mats[(int)q.Map.Get("material").I];
				mesh.Add(s);
			}
			meshes.Add(mesh);
		}
		var scene = new PackedScene();
		foreach (var o in new Walk(L(j, "nodes")))
		{
			var d = o.Map;
			if (!d.Has("mesh")) continue;
			var node = new MeshInstance3D { name = d.Get("name", "").Str.Replace(".", "_"), mesh = meshes[(int)d.Get("mesh").I] };
			Var P(string k, Var other) { if (!d.Has(k)) return other; var l = d.Get(k).List; return Var.V3(l.At(0).S, l.At(1).S, l.At(2).S); }
			node.position = P("translation", Vector3.ZERO);
			if (d.Has("rotation")) { var l = d.Get("rotation").List; node.quaternion = Var.F(Var.QUAT, l.At(0).S, l.At(1).S, l.At(2).S, l.At(3).S); }
			if (d.Has("scale")) node.scale = P("scale", Vector3.ONE);
			scene.Nodes.Add(node);
			node.Template();
		}
		return scene;
	}
}
}
