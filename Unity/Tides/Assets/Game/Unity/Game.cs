using System;
using System.Collections;
using System.IO;
using TidesRuntime;
using UnityEngine.Rendering;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Runs the game in a Unity player: one step per frame, then the picture.</summary>
public sealed class Game : U.MonoBehaviour
{
	public static Game Now;
	/// <summary>Kept here so that they are part of the build.</summary>
	public U.Shader[] shaders;
	SceneTree tree;
	Bodies bodies;
	Sound sound;
	Desk desk;
	Hands hands;
	Trial trial;
	double cost;
	U.Camera lens;
	double before, last;
	bool focused = true, ended, alone;

	/// <summary>Folder for saves inside "all". What the first version saved is copied once and never changed.</summary>
	static string Folder(string all)
	{
		string mine = Path.Combine(all, "Unity"), old = Path.Combine(all, "Archipel"), part = mine + ".neu-" + Guid.NewGuid().ToString("N");
		if (Directory.Exists(mine)) return mine;
		try
		{
			// The copy gets its final name only when it is complete.
			Directory.CreateDirectory(Path.Combine(part, "saves", "archiv"));
			foreach (var n in new[] { "settings.cfg", "talks.json" }) if (File.Exists(Path.Combine(old, n))) File.Copy(Path.Combine(old, n), Path.Combine(part, n));
			foreach (var sub in new[] { "saves", Path.Combine("saves", "archiv") })
			{
				if (!Directory.Exists(Path.Combine(old, sub))) continue;
				foreach (var f in Directory.GetFiles(Path.Combine(old, sub)))
				{
					var n = Path.GetFileName(f);
					bool ours = n.EndsWith(".tide", StringComparison.Ordinal) || n.EndsWith(".tide.bak", StringComparison.Ordinal) || n.EndsWith(".key", StringComparison.Ordinal) || n.EndsWith("-blocked.txt", StringComparison.Ordinal);
					foreach (var test in new[] { "qa-", "network-qa-", "bench-", "runtime-", "encounters-" }) if (n.StartsWith(test, StringComparison.Ordinal)) ours = false;
					if (ours) File.Copy(f, Path.Combine(part, sub, n));
				}
			}
			Directory.Move(part, mine);
		}
		catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
			// A second instance may already have finished its own independent copy.
			if (!Directory.Exists(mine))
			{
				U.Debug.LogWarning("Old saves could not be copied: " + e.Message);
				Directory.CreateDirectory(mine);
			}
		}
		return mine;
	}
	/// <summary>Paths and hooks that the rules need, for the player and for tests in the editor.</summary>
	public static void Ground(string user)
	{
		Files.Res = Path.Combine(U.Application.streamingAssetsPath, "res").Replace('\\', '/');
		Files.User = user.Replace('\\', '/');
		Loader.Install();
		Speech.Install();
		HTTPClient.Prime();
		Loader.Imported = p => U.Resources.Load(Shelf.Key(p)) != null;
		Loader.SizeOf = p => { var t = Shelf.Picture(p); return t ? (t.width, t.height) : (0, 0); };
		Loader.HasShader = p => { var n = Path.GetFileNameWithoutExtension(p); return n.Length > 0; };
		FontVariation.Folder = Path.Combine(U.Application.streamingAssetsPath, "fonts");
		Image.ToPng = Png;
		Image.FromFile = b => { var t = new U.Texture2D(2, 2, U.TextureFormat.RGBA32, false); if (!U.ImageConversion.LoadImage(t, b)) return null; var i = Upright(t); Bodies.Drop(t); return i; };
		RenderingServer.Method = "forward_plus";
		Registry.Load();
		SceneTree.MakeRoot = () => new Window();
	}
	static Image Upright(U.Texture2D t)
	{
		var c = t.GetPixels32();
		var b = new byte[c.Length * 4];
		int w = t.width, h = t.height;
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var p = c[(h - 1 - y) * w + x]; int k = (y * w + x) * 4; b[k] = p.r; b[k + 1] = p.g; b[k + 2] = p.b; b[k + 3] = p.a; }
		return new Image(w, h, b);
	}
	public static byte[] Png(Image i)
	{
		int w = i.w, h = i.h;
		var flipped = new byte[i.rgba.Length];
		for (int y = 0; y < h; y++) Buffer.BlockCopy(i.rgba, y * w * 4, flipped, (h - 1 - y) * w * 4, w * 4);
		return U.ImageConversion.EncodeArrayToPNG(flipped, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h);
	}

	/// <summary>Where programs keep their files. Mono names a folder on the Mac that often does not exist there.</summary>
	static string Library()
	{
#if UNITY_STANDALONE_OSX
		return Path.Combine(System.Environment.GetEnvironmentVariable("HOME") ?? "/tmp", "Library/Application Support");
#else
		return System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData);
#endif
	}
	void Awake()
	{
		Now = this;
		U.Application.runInBackground = true;
		var a = System.Environment.GetCommandLineArgs();
		int from = Array.IndexOf(a, "--");
		OS.Args = from < 0 ? new string[0] : new ArraySegment<string>(a, from + 1, a.Length - from - 1).ToArray();
		OS.Executable = a[0];
		string user = null, script = null, orders = null, home = Path.Combine(Library(), "TidesOfFortune");
		for (int i = 0; i + 1 < a.Length && a[i] != "--"; i++)
		{
			if (a[i] == "-user") { user = Path.GetFullPath(a[i + 1]); Directory.CreateDirectory(user); }
			if (a[i] == "-home") { home = Path.GetFullPath(a[i + 1]); Directory.CreateDirectory(home); }
			if (a[i] == "-cap") int.TryParse(a[i + 1], out ceiling); // Bildrate höchstens so hoch, etwa für Tests nebenher
			if (a[i] == "-trial") orders = Path.GetFullPath(a[i + 1]);
			if (a[i] == "-script") script = a[i + 1];
			if (a[i] == "-work") Files.Work = Path.GetFullPath(a[i + 1]).Replace('\\', '/');
		}
		Ground(user ?? Folder(home));
		// Without a graphics card (-batchmode -nographics) only the rules run, as a server.
		bool blind = U.SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
		if (blind)
		{
			var feature = OS.Feature;
			OS.Feature = n => n == "dedicated_server" ? script == null : feature(n);
			lens = GetComponent<U.Camera>();
			if (lens) lens.enabled = false;
			U.AudioListener.pause = true;
		}
		else
		{
			U.Shader.WarmupAllShaders();
			lens = GetComponent<U.Camera>();
			if (!lens) lens = gameObject.AddComponent<U.Camera>();
			if (!GetComponent<U.AudioListener>()) gameObject.AddComponent<U.AudioListener>();
			lens.cullingMask = 0;
			Painter.Main = lens;
			Stage.At = bodies = new Bodies();
			AudioServer.At = sound = new Sound(gameObject);
			if (Array.IndexOf(a, "-mute") >= 0) U.AudioListener.volume = 0; // Tests laufen still
			DisplayServer.At = desk = new Desk();
			// A test script makes its own keys. The real window and real devices must not get in its way.
			alone = script != null;
			if (!alone) hands = new Hands();
			if (orders != null) trial = new Trial(orders, Path.Combine(Path.GetDirectoryName(orders), "shots"));
		}
		if (script != null) { tree = (SceneTree)((ClassRef)Classes.Path("test/" + script).O_).@new().O_; if (!tree.Ended) tree.Begin(); desk?.Update(); }
		else
		{
			tree = new SceneTree();
			tree.Begin();
			desk?.Update();
			tree.root.add_child(GameMain.New());
		}
		before = last = U.Time.realtimeSinceStartupAsDouble;
		StartCoroutine(After());
	}
	int ceiling;
	void Update()
	{
		if (tree == null || ended) return;
		double now = U.Time.realtimeSinceStartupAsDouble, dt = Math.Min(.25, now - before);
		before = now;
		int cap = (int)Engine.max_fps.I;
		if (ceiling > 0 && (cap <= 0 || cap > ceiling)) cap = ceiling;
		if (U.Application.targetFrameRate != (cap > 0 ? cap : -1)) U.Application.targetFrameRate = cap > 0 ? cap : -1;
		desk?.Update();
		trial?.Update(now, now - last, cost);
		last = now;
		hands?.Update(now, tree.root.O_ as Viewport, focused || trial != null);
		Engine.Fps = Engine.Fps + (1 / Math.Max(1e-4, dt) - Engine.Fps) * .05;
		Host.Frame(tree, dt);
		cost = (U.Time.realtimeSinceStartupAsDouble - now) * 1000;
		sound?.Update();
		if (tree.Ended) { ended = true; Quit(); }
	}
	IEnumerator After() { var end = new U.WaitForEndOfFrame(); while (!ended) { yield return end; Host.Shown(); } }
	void OnApplicationFocus(bool on)
	{
		if (alone || trial != null || focused == on) return;
		focused = on;
		if (!on) Input.Release();
		if (tree != null) tree.Focus(on);
	}
	// Ein abgebrochener Schließversuch (z. B. Speichern fehlgeschlagen) darf
	// einen weiteren Klick auf das Fensterkreuz nicht blockieren.
	static bool Leave()
	{
		if (Now == null || Now.ended || Now.tree == null) return true;
		Now.tree.Close();
		return Now.tree.Ended;
	}
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
	[System.Runtime.InteropServices.DllImport("libc")] static extern void _exit(int code);
	static void Gone() { if (Now != null && Now.ended) _exit(Now.tree.Code); }
#elif !UNITY_EDITOR
	[System.Runtime.InteropServices.DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
	[System.Runtime.InteropServices.DllImport("kernel32")] static extern bool TerminateProcess(IntPtr process, uint code);
	/// <summary>Everything is saved by now. Mono sometimes waits forever for its own threads here, so the process ends at once.</summary>
	static void Gone() { if (Now != null && Now.ended) TerminateProcess(GetCurrentProcess(), (uint)Now.tree.Code); }
#else
	static void Gone() { }
#endif
	void OnEnable() { U.Application.wantsToQuit += Leave; U.Application.quitting += Gone; }
	void OnDisable() { U.Application.wantsToQuit -= Leave; U.Application.quitting -= Gone; }
	void Quit()
	{
		Mouth.Now?.Close();
		Stage.At = new Backend(); AudioServer.At = new Speaker(); DisplayServer.At = new Display();
		bodies?.Dispose();
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		U.Application.Quit(tree.Code);
#endif
	}
}
}
