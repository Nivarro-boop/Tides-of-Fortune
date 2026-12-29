using System;
using System.Collections.Generic;
using System.IO;
using TidesRuntime;
using Tides.View;
using UnityEditor;
using UnityEngine.Rendering;
using U = UnityEngine;

namespace Tides.Editing
{
/// <summary>Runs the game without a window and saves pictures of it.</summary>
public static class Shots
{
	static TidesPipelineAsset asset;
	static RenderPipelineAsset before, beforeQuality;
	public static U.Camera Lens;
	public static string Arg(string name, string other = "")
	{
		var a = System.Environment.GetCommandLineArgs();
		for (int i = 0; i + 1 < a.Length; i++) if (a[i] == name) return a[i + 1];
		return other;
	}
	/// <summary>Starts the drawing side. The settings of the project stay as they are.</summary>
	public static void Open(int w, int h)
	{
		asset = U.ScriptableObject.CreateInstance<TidesPipelineAsset>();
		before = GraphicsSettings.defaultRenderPipeline;
		beforeQuality = U.QualitySettings.renderPipeline;
		GraphicsSettings.defaultRenderPipeline = asset;
		U.QualitySettings.renderPipeline = asset;
		var user = Path.GetFullPath("../../.work/port/shot-user");
		if (Directory.Exists(user) && Arg("-keep") == "") foreach (var f in Directory.GetFiles(user)) File.Delete(f);
		Directory.CreateDirectory(user);
		Game.Ground(user);
		Stage.At = new Bodies();
		var go = new U.GameObject("Camera") { hideFlags = U.HideFlags.DontSave };
		Lens = go.AddComponent<U.Camera>();
		Lens.targetTexture = new U.RenderTexture(16, 16, 0);
		Lens.enabled = false;
		ShaderUtil.allowAsyncCompilation = false;
		Painter.Main = Lens;
	}
	public static void Close()
	{
		(Stage.At as Bodies)?.Dispose();
		Stage.At = new Backend();
		GraphicsSettings.defaultRenderPipeline = before;
		U.QualitySettings.renderPipeline = beforeQuality;
	}
	public static void Step(SceneTree tree, double dt, bool picture)
	{
		Host.Frame(tree, dt);
		if (picture) Lens.Render();
		Host.Shown();
	}
	public static void Save(SceneTree tree, string name)
	{
		var i = Stage.At.Snapshot((Viewport)tree.root.O_).O_ as Image;
		if (i == null) { U.Debug.Log("SHOT failed " + name); return; }
		var path = Path.GetFullPath("../../.work/port/pics/" + name + ".png");
		File.WriteAllBytes(path, Game.Png(i));
		U.Debug.Log("SHOT " + name + ": " + Bodies.At.painter.Inspect((Viewport)tree.root.O_, null));
	}
	/// <summary>Runs test scripts of the first version one after the other: -tests "visual --kind=3;innshots".</summary>
	public static void Tests()
	{
		int bad = 0;
		try
		{
			Open(1440, 810);
			Files.Work = Path.GetFullPath("../../.work/port/unity").Replace('\\', '/');
			Directory.CreateDirectory(Files.Work);
			double limit = double.Parse(Arg("-limit", "60"), System.Globalization.CultureInfo.InvariantCulture);
			foreach (var line in Arg("-tests").Split(';'))
			{
				var a = line.Trim().Split(' ');
				if (a[0].Length == 0) continue;
				OS.Args = new ArraySegment<string>(a, 1, a.Length - 1).ToArray();
				long faults = G.Faults;
				var made = (SceneTree)((ClassRef)Classes.Path("test/" + a[0]).O_).@new().O_;
				if (!made.Ended) made.Begin();
				var w = System.Diagnostics.Stopwatch.StartNew();
				double last = 0, cpu = 0, step = 0;
				int n = 0;
				while (!made.Ended && w.Elapsed.TotalSeconds < limit)
				{
					double now = w.Elapsed.TotalSeconds, dt = now - last;
					if (dt < 1.0 / 144) { System.Threading.Thread.Sleep(1); continue; }
					last = now;
					Step(made, Math.Min(dt, .25), true);
					cpu += Stage.At.Cpu; step += w.Elapsed.TotalSeconds - now; n++;
				}
				string how = made.Ended ? "exit " + made.Code : "TIME OVER";
				if (!made.Ended || made.Code != 0 || G.Faults > faults) bad++;
				U.Debug.Log("SPEED " + line.Trim() + ": " + how + ", faults " + (G.Faults - faults) + ", " + w.Elapsed.TotalSeconds.ToString("0.0") + " s, " + n + " frames, " + (1000 * step / Math.Max(1, n)).ToString("0.00") + " ms per frame, drawing " + (cpu / Math.Max(1, n)).ToString("0.00") + " ms, " + Stage.At.Draws + " calls, " + Stage.At.Objects + " objects | " + Bodies.At.painter.Inspect((Viewport)made.root.O_, null));
				if (!made.Ended) made.quit(1);
				(made.root.O_ as Node)?.free();
				(Stage.At as Bodies)?.Dispose();
				Stage.At = new Bodies();
			}
		}
		catch (Exception e) { U.Debug.LogException(e); bad++; }
		Close();
		EditorApplication.Exit(bad);
	}
	/// <summary>Main menu after some seconds.</summary>
	public static void Menu()
	{
		int code = 1;
		try
		{
			Open(1440, 810);
			var tree = new SceneTree();
			tree.Begin();
			tree.root.add_child(GameMain.New());
			var w = System.Diagnostics.Stopwatch.StartNew();
			int frames = int.Parse(Arg("-frames", "240"));
			for (int i = 0; i < frames && w.Elapsed.TotalSeconds < 90; i++) { Step(tree, 1 / 60.0, i % 30 == 0 || i > frames - 4); System.Threading.Thread.Sleep(4); }
			U.Debug.Log("SPEED " + frames + " frames in " + w.ElapsedMilliseconds + " ms, faults " + G.Faults + ", drawing " + Stage.At.Cpu.ToString("0.00") + " ms");
			Save(tree, Arg("-name", "un_main"));
			code = 0;
		}
		catch (Exception e) { U.Debug.LogException(e); }
		Close();
		EditorApplication.Exit(code);
	}
}
}
