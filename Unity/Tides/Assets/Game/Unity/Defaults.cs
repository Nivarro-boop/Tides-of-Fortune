using System.Collections.Generic;

namespace Tides.View
{
/// <summary>Start values of the shader settings. Written by Unity/Tools/Port/defaults.py.</summary>
static class Defaults
{
	public static readonly Dictionary<string, Dictionary<string, float[]>> Of = new Dictionary<string, Dictionary<string, float[]>> {
		{ "Abyss", new Dictionary<string, float[]> { { "time_value", new[] { 0f } }, { "daylight", new[] { 1f } }, { "ceiling", new[] { 0f } } } },
		{ "Carpentry", new Dictionary<string, float[]> { { "recoil", new[] { 0f } }, { "wheel_angle", new[] { 0f } }, { "yards", new[] { 0f, 0f, 0f, 0f } }, { "battery", new[] { 0f, 0f, 0f, 0f } } } },
		{ "Flag", new Dictionary<string, float[]> { { "turn", new[] { 0f } }, { "flutter", new[] { 1f } } } },
		{ "Flame", new Dictionary<string, float[]> { { "power", new[] { 2.2f } } } },
		{ "Menu", new Dictionary<string, float[]> { { "title", new[] { 1f } }, { "edge", new[] { 1f } } } },
		{ "Sailcloth", new Dictionary<string, float[]> { { "fold", new[] { 0f } }, { "yards", new[] { 0f, 0f, 0f, 0f } }, { "surface_area", new[] { 1f, 1f, 1f, 1f } }, { "fill", new[] { 0.7f, 0.7f, 0.7f, 0.7f } }, { "onboard", new[] { 0f } } } },
		{ "Veil", new Dictionary<string, float[]> { { "strength", new[] { 0.26f } }, { "reach", new[] { 0.42f } }, { "tint", new[] { 0f, 0f, 0f, 1f } } } },
		{ "Water", new Dictionary<string, float[]> { { "sun", new[] { 0.7f, 0.65f, -0.26f } }, { "sunlight", new[] { 2.6f, 2.4f, 2f } }, { "skylight", new[] { 0.35f, 0.45f, 0.55f } }, { "mist", new[] { 0.48f, 0.75f, 0.89f } }, { "gain", new[] { 1f } }, { "swell", new[] { 1f } }, { "water_time", new[] { 0f } }, { "fog_power", new[] { 0.004f } }, { "reach", new[] { 560f } }, { "mirror", new[] { 0f } }, { "detail", new[] { 1f } }, { "wake", new[] { 0f, 0f } }, { "heading", new[] { 0f, -1f } }, { "wake_range", new[] { 0f } }, { "beam", new[] { 1.5f } }, { "stern", new[] { 3f } }, { "low_sun", new[] { 0f } }, { "storm", new[] { 0f } }, { "sea_glow", new[] { 0.01f, 0.523f, 0.692f } } } },
	};
	public static void Give(UnityEngine.Material m, string shader)
	{
		if (!Of.TryGetValue(shader, out var all)) return;
		foreach (var p in all)
		{
			var v = p.Value;
			if (v.Length == 1) m.SetFloat(p.Key, v[0]);
			else m.SetVector(p.Key, new UnityEngine.Vector4(v[0], v[1], v.Length > 2 ? v[2] : 0, v.Length > 3 ? v[3] : 0));
		}
	}
}
}
