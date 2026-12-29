#pragma warning disable
using System;
using System.Diagnostics;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Builds many different people and prints how long one takes. The sum of all corners must stay the same when the building code gets faster.</summary>
public sealed class TestFigures : SceneTree
{
	public static TestFigures New() => new TestFigures();
	static ulong sum;
	static void Mix(float f) { sum = (sum ^ (uint)BitConverter.ToInt32(BitConverter.GetBytes((float)Math.Round(f, 3) + 0f), 0)) * 1099511628211UL; }
	public override Var _initialize()
	{
		Var studio = (Var)ArtStudio.New();
		for (int lod = 0; lod < 2; lod++)
		{
			sum = 14695981039346656037UL;
			var w = new Stopwatch();
			long corners = 0;
			double worst = 0;
			for (int k = 0; k < 24; k++)
			{
				var s = (Var)ArtSailor.New();
				root.add_child(s);
				double t = w.Elapsed.TotalMilliseconds;
				w.Start();
				s.setup(studio, A(k % 5, k % 4, k % 7, k % 4, k % 8, (k * 3 + 1) % 8, k % 3, k % 5), A(-1, k % 5 == 0 ? 11 : -1, k % 6 == 0 ? 14 : -1), lod);
				w.Stop();
				t = w.Elapsed.TotalMilliseconds - t;
				if (k > 0) worst = Math.Max(worst, t);
				var a = ((Mesh)((MeshInstance3D)((ArtSailor)s.O_).mesh_instance.O_).mesh.O_).surface_get_arrays(0);
				foreach (long part in new[] { 0L, 1L, 3L, 4L, 5L, 10L, 11L })
				{
					var l = a[part].O_ as Seq;
					if (l == null) continue;
					if (part == 0) corners += l.Count;
					for (int i = 0; i < l.Count; i++)
					{
						var v = l.At(i);
						if (v.IsNum) Mix((float)v.R); else { Mix(v.X_); Mix(v.Y_); Mix(v.Z_); Mix(v.W_); }
					}
				}
			}
			Out("FIGURES lod " + lod + ": " + (w.Elapsed.TotalMilliseconds / 24).ToString("0.0") + " ms each, worst " + worst.ToString("0.0") + ", corners " + corners + ", sum " + sum.ToString("x"));
		}
		quit();
		return default;
	}
}
}
