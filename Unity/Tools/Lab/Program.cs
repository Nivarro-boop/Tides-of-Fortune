using System;
using System.Diagnostics;
using System.Threading;
using TidesRuntime;

/// Runs a test without Unity, from the project folder: lab test/taproom [args]
static class Program
{
	static int Main(string[] a)
	{
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		Files.User = System.Environment.GetEnvironmentVariable("TIDES_USER") ?? System.IO.Path.Combine(AppContext.BaseDirectory, "user");
		System.IO.Directory.CreateDirectory(Files.User);
		OS.Executable = System.Environment.ProcessPath;
		var args = new string[Math.Max(0, a.Length - 1)];
		Array.Copy(a, Math.Min(1, a.Length), args, 0, args.Length);
		OS.Args = args;
		Files.Res = System.IO.Path.GetFullPath("Unity/Tides/Assets/StreamingAssets/res").Replace((char)92, (char)47);
		Files.Work = System.IO.Path.GetFullPath(".work/lab/out").Replace((char)92, (char)47);
		System.IO.Directory.CreateDirectory(Files.Work);
		Loader.Install();
		Paper.Install();
		FontVariation.Folder = System.IO.Path.GetFullPath("Unity/Tides/Assets/StreamingAssets/fonts");
		Tides.Registry.Load();
		SceneTree.MakeRoot = () => new Window();
		bool scene = a[0] == "main";
		Var c = scene ? Classes.Script(typeof(Tides.GameMain)) : Classes.Path(a[0]);
		if (c.K_ == 0) { Console.WriteLine("unknown script " + a[0]); return 99; }
		int code = 98;
		var t = new System.Threading.Thread(() =>
		{
			try
			{
				var tree = scene ? new SceneTree() : (SceneTree)((ClassRef)c.O_).@new().O_;
				if (scene) tree.root.add_child(((ClassRef)c.O_).@new());
				if (!tree.Ended) tree.Begin();
				var w = Stopwatch.StartNew();
				double last = 0;
				while (!tree.Ended)
				{
					double now = w.Elapsed.TotalSeconds;
					double dt = now - last;
					if (dt < 1.0 / 144) { System.Threading.Thread.Sleep(1); continue; }
					last = now;
					Host.Frame(tree, Math.Min(dt, .25)); Host.Shown();
				}
				code = tree.Code;
			}
			catch (Exception e) { Console.WriteLine("SCRIPT ERROR: " + e); G.Faults++; }
		}, 64 << 20);
		t.Start();
		t.Join();
		if (G.Faults > 0) Console.WriteLine("FAULTS " + G.Faults);
		if (Node.Trace != null)
		{
			var by = new System.Collections.Generic.Dictionary<string, int>();
			foreach (var n in Node.Trace) if (!n.Key.is_inside_tree().Ok) { var l = n.Value.Split('\n'); string s = n.Key.GetType().Name; foreach (var x in l) if (x.Contains("Tides.")) { s += " <" + x.Trim(); break; } by.TryGetValue(s, out int k); by[s] = k + 1; }
			foreach (var k in by) Console.WriteLine("LOOSE " + k.Value + " " + k.Key);
		}
		return code;
	}
}
