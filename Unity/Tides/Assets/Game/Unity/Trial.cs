using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TidesRuntime;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Key = UnityEngine.InputSystem.Key;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>
/// Plays the finished game from a list of orders (-trial file) through made-up devices, the same way real keys and the real mouse arrive.
/// Orders: wait 2 | key N | hold W 3 | type Text | move x y | click x y | turn dx dy | shot name | stat name | size w h | quit
/// Places are given for a window of 1440 x 810.
/// </summary>
public sealed class Trial
{
	readonly Queue<string[]> orders;
	readonly Keyboard board;
	readonly Mouse mouse;
	readonly string folder;
	readonly HashSet<Key> down = new HashSet<Key>();
	readonly Queue<Action> next = new Queue<Action>();
	readonly List<double> frames = new List<double>();
	double until, rules, loud;
	readonly float[] wave = new float[256];
	int cleaned;
	Key held;

	public Trial(string file, string to)
	{
		orders = new Queue<string[]>(File.ReadAllLines(file).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split(' ')));
		folder = to;
		Directory.CreateDirectory(to);
		// Input of the person at the computer must not disturb the run.
		foreach (var d in InputSystem.devices.ToArray()) if (d is Keyboard || d is Mouse) InputSystem.DisableDevice(d);
		board = InputSystem.AddDevice<Keyboard>("Trial keyboard");
		mouse = InputSystem.AddDevice<Mouse>("Trial mouse");
		board.MakeCurrent(); mouse.MakeCurrent();
		InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
	}
	static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
	static Key Named(string s) => s.Length == 1 && char.IsDigit(s[0]) ? (s == "0" ? Key.Digit0 : Key.Digit1 + (s[0] - '1')) : (Key)Enum.Parse(typeof(Key), s, true);
	void Send() => InputSystem.QueueStateEvent(board, new KeyboardState(down.ToArray()));
	U.Vector2 Place(string x, string y) => new U.Vector2(N(x) * U.Screen.width / 1440f, U.Screen.height - N(y) * U.Screen.height / 810f);
	U.Vector2 at;
	void Mouse(U.Vector2 to, U.Vector2 way, bool pressed) { at = to; InputSystem.QueueStateEvent(mouse, new MouseState { position = to, delta = way }.WithButton(MouseButton.Left, pressed)); }

	/// <summary>Called once per frame; step is what the rules needed in the last frame, in milliseconds.</summary>
	public void Update(double now, double dt, double step)
	{
		frames.Add(dt * 1000); rules += step;
		if (dt > .1) G.Out(string.Format(CultureInfo.InvariantCulture, "SLOW frame {0:0} ms at {1:0.0} s, rules {2:0} ms", dt * 1000, now, step));
		U.AudioListener.GetOutputData(wave, 0);
		double sum = 0; foreach (float w in wave) sum += w * w;
		loud = Math.Max(loud, Math.Sqrt(sum / wave.Length));
		if (next.Count > 0) { next.Dequeue()(); return; }
		if (now < until) return;
		if (held != Key.None) { down.Remove(held); held = Key.None; Send(); }
		if (orders.Count == 0) return;
		var o = orders.Dequeue();
		try { Do(o, now); } catch (Exception e) { G.Err("SCRIPT ERROR: trial " + string.Join(" ", o) + ": " + e.Message); }
	}
	void Do(string[] o, double now)
	{
		switch (o[0])
		{
			case "wait": until = now + N(o[1]); break;
			case "key": { var k = Named(o[1]); down.Add(k); Send(); next.Enqueue(() => { }); next.Enqueue(() => { down.Remove(k); Send(); }); next.Enqueue(() => { }); break; }
			case "hold": held = Named(o[1]); down.Add(held); Send(); until = now + N(o[2]); break;
			case "type": foreach (char c in string.Join(" ", o.Skip(1))) { char t = c; next.Enqueue(() => InputSystem.QueueTextEvent(board, t)); } break;
			case "move": Mouse(Place(o[1], o[2]), default, false); break;
			case "click": { var p = Place(o[1], o[2]); Mouse(p, default, false); next.Enqueue(() => { }); next.Enqueue(() => Mouse(p, default, true)); next.Enqueue(() => { }); next.Enqueue(() => Mouse(p, default, false)); next.Enqueue(() => { }); break; }
			case "turn": { var d = new U.Vector2(N(o[1]) / 20, -N(o[2]) / 20); for (int i = 0; i < 20; i++) next.Enqueue(() => Mouse(at, d, false)); next.Enqueue(() => Mouse(at, default, false)); break; }
			case "shot": U.ScreenCapture.CaptureScreenshot(Path.Combine(folder, o[1] + ".png")); next.Enqueue(() => { }); next.Enqueue(() => { }); break;
			case "size": U.Screen.SetResolution((int)N(o[1]), (int)N(o[2]), U.FullScreenMode.Windowed); break;
			case "stat":
				if (o.Length > 1 && frames.Count > 2)
				{
					var s = frames.OrderBy(f => f).ToArray();
					G.Out(string.Format(CultureInfo.InvariantCulture, "TRIAL {0}: {1:0} fps, median {2:0.0} ms, p99 {3:0.0} ms, worst {4:0.0} ms, rules {5:0.00} ms, drawing {6:0.00} ms, gc {7}, {8} calls, faults {9}, {10}x{11}, sound {12:0.000}", o[1], 1000 * s.Length / s.Sum(), s[s.Length / 2], s[(int)(s.Length * .99)], s[s.Length - 1], rules / s.Length, Stage.At.Cpu, GC.CollectionCount(0) - cleaned, Stage.At.Draws, G.Faults, U.Screen.width, U.Screen.height, loud));
				}
				frames.Clear(); rules = loud = 0; cleaned = GC.CollectionCount(0);
				break;
			case "quit": U.Application.Quit(); break;
			default: throw new Exception("unknown order");
		}
	}
}
}
