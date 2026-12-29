using UnityEditor;
using UnityEngine;

namespace Tides.Editing
{
/// <summary>How pictures and sounds of the game are imported.</summary>
public sealed class Imports : AssetPostprocessor
{
	const string Root = "Assets/Resources/assets/";
	/// <summary>The far sea mirrors the sky at a flat angle, so every step between two values of its slopes shows as a hard spot.
	/// This picture keeps fine values, above all in its small sizes, instead of the few a packed picture has left there.</summary>
	static bool Fine(string n) => n == "sea";
	void OnPreprocessTexture()
	{
		if (!assetPath.StartsWith(Root)) return;
		var t = (TextureImporter)assetImporter;
		string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
		bool matter = n.StartsWith("matter_"), slope = n.EndsWith("_nor_gl") || n == "leaves_n" || n == "matter_normal";
		bool color = n.EndsWith("_Diffuse") || n == "figure_c" || n == "leaves" || n == "matter_albedo";
		t.textureType = TextureImporterType.Default;
		t.sRGBTexture = color;
		t.mipmapEnabled = true;
		t.streamingMipmaps = false;
		t.maxTextureSize = 8192;
		t.npotScale = TextureImporterNPOTScale.None;
		t.filterMode = FilterMode.Trilinear;
		t.anisoLevel = 8;
		t.wrapMode = n.StartsWith("leaves") || n.StartsWith("figure_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
		t.alphaIsTransparency = false;
		t.alphaSource = n == "leaves" || n == "sea" || n == "clouds" || n.StartsWith("figure_") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
		if (matter)
		{
			var s = new TextureImporterSettings();
			t.ReadTextureSettings(s);
			s.textureShape = TextureImporterShape.Texture2DArray;
			s.flipbookColumns = 4;
			s.flipbookRows = 8;
			t.SetTextureSettings(s);
		}
		var p = t.GetPlatformTextureSettings("Standalone");
		p.overridden = true;
		p.maxTextureSize = 8192;
		p.format = Fine(n) ? TextureImporterFormat.RGBAHalf : n == "tide" ? TextureImporterFormat.RGB24 : slope ? TextureImporterFormat.BC5 : n.EndsWith("_Rough") ? TextureImporterFormat.BC4 : TextureImporterFormat.BC7;
		p.compressionQuality = 50;
		t.SetPlatformTextureSettings(p);
	}
	/// <summary>The game counts rows from the top, Unity from the bottom.</summary>
	void OnPostprocessTexture(Texture2D t)
	{
		if (!assetPath.StartsWith(Root)) return;
		int w = t.width, h = t.height;
		var from = t.GetPixels32(0);
		var to = new Color32[from.Length];
		for (int y = 0; y < h; y++) System.Array.Copy(from, y * w, to, (h - 1 - y) * w, w);
		if (Fine(System.IO.Path.GetFileNameWithoutExtension(assetPath))) { Smooth(t, System.Array.ConvertAll(to, c => (Color)c), w, h); return; }
		t.SetPixels32(to, 0);
		t.Apply(true, false);
	}
	static void Smooth(Texture2D t, Color[] px, int w, int h)
	{
		if (t.format != TextureFormat.RGBAHalf && t.format != TextureFormat.RGBAFloat) Debug.LogError("Sea: fine values are lost in " + t.format);
		for (int level = 0; level < t.mipmapCount; level++)
		{
			t.SetPixels(px, level);
			int W = Mathf.Max(1, w / 2), H = Mathf.Max(1, h / 2);
			var half = new Color[W * H];
			for (int y = 0; y < H; y++)
				for (int x = 0; x < W; x++)
				{
					int x0 = Mathf.Min(x * 2, w - 1), x1 = Mathf.Min(x * 2 + 1, w - 1), y0 = Mathf.Min(y * 2, h - 1) * w, y1 = Mathf.Min(y * 2 + 1, h - 1) * w;
					half[y * W + x] = (px[y0 + x0] + px[y0 + x1] + px[y1 + x0] + px[y1 + x1]) * .25f;
				}
			px = half; w = W; h = H;
		}
		t.Apply(false, false);
	}
	public override uint GetVersion() => 4;
	void OnPreprocessAudio()
	{
		if (!assetPath.StartsWith(Root)) return;
		var a = (AudioImporter)assetImporter;
		bool longer = new System.IO.FileInfo(assetPath).Length > 150000;
		var s = a.defaultSampleSettings;
		s.loadType = longer ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
		s.compressionFormat = AudioCompressionFormat.Vorbis;
		s.quality = .8f;
		s.preloadAudioData = true;
		a.defaultSampleSettings = s;
	}
}
}
