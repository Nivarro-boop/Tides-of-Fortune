using System;
using System.Diagnostics;
using TidesRuntime;

namespace Tides.Editing
{
/// <summary>Runs the rules without a picture and prints how long they take.</summary>
public static class Speed
{
	public static void Run()
	{
		int code = 1;
		try
		{
			Files.Res = System.IO.Path.GetFullPath("Assets/StreamingAssets/res");
			Files.User = System.IO.Path.GetFullPath("../../.work/port/speed-user");
			System.IO.Directory.CreateDirectory(Files.User);
			Loader.Install();
			FontVariation.Folder = System.IO.Path.GetFullPath("Assets/StreamingAssets/fonts");
			Registry.Load();
			SceneTree.MakeRoot = () => new Window();
			var tree = new SceneTree();
			var w = Stopwatch.StartNew();
			tree.Begin(); tree.root.add_child(GameMain.New());
			UnityEngine.Debug.Log("SPEED start " + w.ElapsedMilliseconds + " ms");
			for (int k = 0; k < 6; k++)
			{
				w.Restart();
				for (int i = 0; i < 100; i++) Host.Frame(tree, 1 / 60.0);
				UnityEngine.Debug.Log("SPEED menu frame " + w.Elapsed.TotalMilliseconds / 100 + " ms");
			}
			UnityEngine.Debug.Log("SPEED faults " + G.Faults);
			code = 0;
		}
		catch (Exception e) { UnityEngine.Debug.LogException(e); }
		UnityEditor.EditorApplication.Exit(code);
	}
}
}
