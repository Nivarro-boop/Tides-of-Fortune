using System;
using System.Collections.Generic;
using TidesRuntime;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using Key = UnityEngine.InputSystem.Key;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Screens and window.</summary>
public sealed class Desk : Display
{
	readonly List<U.DisplayInfo> screens = new List<U.DisplayInfo>();
	int w, h;
	public override string Name => "Windows";
	void Look() { screens.Clear(); U.Screen.GetDisplayLayout(screens); }
	public override int Screens { get { Look(); return Math.Max(1, screens.Count); } }
	public override int Current { get { Look(); int i = screens.IndexOf(U.Screen.mainWindowDisplayInfo); return Math.Max(0, i); } }
	public override Var ScreenSize(int i) { Look(); if (i < 0 || i >= screens.Count) return Var.V2i(1920, 1080); return Var.V2i(screens[i].width, screens[i].height); }
	public override Var Usable(int i)
	{
		Look();
		if (i < 0 || i >= screens.Count) return base.Usable(i);
		var a = screens[i].workArea;
		return Var.F(Var.RECT2I, a.x, a.y, a.width, a.height);
	}
	public override Var Size => Var.V2i(U.Screen.width, U.Screen.height);
	public override Var At { get { var p = U.Screen.mainWindowPosition; return Var.V2i(p.x, p.y); } }
	public override void SetMode(long m)
	{
		mode = m;
		var s = ScreenSize(Current);
		if (m >= 3) U.Screen.SetResolution((int)s.X_, (int)s.Y_, m == 4 ? U.FullScreenMode.ExclusiveFullScreen : U.FullScreenMode.FullScreenWindow);
		else if (m == 2) { var u = Usable(Current); U.Screen.SetResolution((int)u.Z_, (int)u.W_ - 32, U.FullScreenMode.Windowed); }
		else U.Screen.SetResolution((int)size.X_, (int)size.Y_, U.FullScreenMode.Windowed);
	}
	public override void SetSize(Var s) { size = s; if (mode < 3) U.Screen.SetResolution((int)s.X_, (int)s.Y_, U.FullScreenMode.Windowed); }
	public override void SetScreen(int i) { Look(); if (i >= 0 && i < screens.Count && i != Current) { var d = screens[i]; U.Screen.MoveMainWindowTo(d, U.Vector2Int.zero); } }
	public override void SetSync(bool on) { U.QualitySettings.vSyncCount = on ? 1 : 0; }
	/// <summary>Tells the game when the window has a new size.</summary>
	public void Update()
	{
		if (U.Screen.width == w && U.Screen.height == h || U.Screen.width < 2) return;
		w = U.Screen.width; h = U.Screen.height;
		Told(Var.V2i(w, h));
	}
}

/// <summary>Turns keys, mouse and typed letters into events of the game.</summary>
public sealed class Hands
{
	static readonly Dictionary<Key, long> places = new Dictionary<Key, long> {
		{ Key.Space, K.KEY_SPACE }, { Key.Enter, K.KEY_ENTER }, { Key.Tab, K.KEY_TAB }, { Key.Escape, K.KEY_ESCAPE }, { Key.Backspace, K.KEY_BACKSPACE }, { Key.Delete, K.KEY_DELETE }, { Key.Insert, K.KEY_INSERT },
		{ Key.Home, K.KEY_HOME }, { Key.End, K.KEY_END }, { Key.PageUp, K.KEY_PAGEUP }, { Key.PageDown, K.KEY_PAGEDOWN }, { Key.LeftArrow, K.KEY_LEFT }, { Key.RightArrow, K.KEY_RIGHT }, { Key.UpArrow, K.KEY_UP }, { Key.DownArrow, K.KEY_DOWN },
		{ Key.LeftShift, K.KEY_SHIFT }, { Key.RightShift, K.KEY_SHIFT }, { Key.LeftCtrl, K.KEY_CTRL }, { Key.RightCtrl, K.KEY_CTRL }, { Key.LeftAlt, K.KEY_ALT }, { Key.RightAlt, K.KEY_ALT }, { Key.CapsLock, K.KEY_CAPSLOCK },
		{ Key.Comma, 44 }, { Key.Period, 46 }, { Key.Slash, 47 }, { Key.Semicolon, 59 }, { Key.Quote, 39 }, { Key.LeftBracket, 91 }, { Key.RightBracket, 93 }, { Key.Backslash, 92 }, { Key.Minus, 45 }, { Key.Equals, 61 }, { Key.Backquote, 96 }, { Key.OEM1, 60 },
		{ Key.NumpadEnter, K.KEY_KP_ENTER }, { Key.NumpadPlus, 4194437 }, { Key.NumpadMinus, 4194435 }, { Key.NumpadMultiply, 4194433 }, { Key.NumpadDivide, 4194434 }, { Key.NumpadPeriod, 4194436 } };
	static readonly HashSet<Key> repeats = new HashSet<Key> { Key.Backspace, Key.Delete, Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow };
	readonly Queue<char> typed = new Queue<char>();
	Keyboard board;
	Key held;
	double next, lastClick;
	int lastButton;
	U.Vector2 lastAt, mouse = new U.Vector2(-1, -1);
	bool caught;

	static Hands()
	{
		for (int i = 0; i < 26; i++) places[Key.A + i] = 65 + i;
		for (int i = 0; i < 9; i++) places[Key.Digit1 + i] = 49 + i;
		places[Key.Digit0] = 48;
		for (int i = 0; i < 12; i++) places[Key.F1 + i] = K.KEY_F1 + i;
		for (int i = 0; i < 10; i++) places[Key.Numpad0 + i] = 4194438 + i;
	}
	public Hands()
	{
		Input.Pointer = m =>
		{
			caught = m == Input.MOUSE_MODE_CAPTURED;
			U.Cursor.lockState = caught ? U.CursorLockMode.Locked : m == Input.MOUSE_MODE_CONFINED ? U.CursorLockMode.Confined : U.CursorLockMode.None;
			U.Cursor.visible = m == Input.MOUSE_MODE_VISIBLE || m == Input.MOUSE_MODE_CONFINED;
		};
		LineEdit.Paste = () => U.GUIUtility.systemCopyBuffer ?? "";
		LineEdit.Copy = s => U.GUIUtility.systemCopyBuffer = s;
	}
	void Typed(char c) => typed.Enqueue(c);
	/// <summary>Key as the letter that is printed on it.</summary>
	static long Letter(Keyboard b, Key k, long place)
	{
		if (place < 33 || place > 126) return place;
		var name = b[k].displayName;
		if (name == null || name.Length != 1) return place;
		char c = char.ToUpperInvariant(name[0]);
		return c;
	}
	void With(InputEventWithModifiers e) { e.shift_pressed = board.shiftKey.isPressed; e.ctrl_pressed = board.ctrlKey.isPressed; e.alt_pressed = board.altKey.isPressed; }
	public void Update(double now, Viewport view, bool focused)
	{
		if (board != Keyboard.current) { if (board != null) board.onTextInput -= Typed; board = Keyboard.current; if (board != null) board.onTextInput += Typed; }
		if (!focused) { typed.Clear(); return; }
		if (board != null) Keys(now);
		if (Mouse.current != null && view != null) Mice(Mouse.current, now, view);
	}
	void Keys(double now)
	{
		foreach (var p in places)
		{
			var c = board[p.Key];
			if (c == null) continue;
			bool down = c.wasPressedThisFrame, up = c.wasReleasedThisFrame, again = held == p.Key && c.isPressed && now >= next;
			if (!down && !up && !again) continue;
			var e = new InputEventKey { physical_keycode = p.Value, keycode = Letter(board, p.Key, p.Value), pressed = down || again, echo = again };
			With(e);
			if (down && repeats.Contains(p.Key)) { held = p.Key; next = now + .42; }
			else if (again) next = now + .034;
			if ((down || again) && typed.Count > 0 && (p.Value == 32 || p.Value > 32 && p.Value < 127 || p.Value >= 4194433 && p.Value <= 4194438 + 9)) { char t = typed.Dequeue(); if (t >= 32 && t != 127) e.unicode = (int)t; }
			Input.parse_input_event(e);
			if (down && up) { var r = new InputEventKey { physical_keycode = e.physical_keycode, keycode = e.keycode }; With(r); Input.parse_input_event(r); }
		}
		// Letters without a new key: a key held down, or signs made of two keys.
		while (typed.Count > 0) { char t = typed.Dequeue(); if (t >= 32 && t != 127) Input.parse_input_event(new InputEventKey { pressed = true, echo = true, unicode = (int)t }); }
	}
	void Mice(Mouse m, double now, Viewport view)
	{
		float s = view.Stretch, high = U.Screen.height;
		var raw = m.position.ReadValue();
		var at = new U.Vector2(raw.x / s, (high - raw.y) / s);
		var way = m.delta.ReadValue();
		if (caught) at = new U.Vector2(view.VisibleSize.x / 2, view.VisibleSize.y / 2);
		var place = Var.V2(at.x, at.y);
		long mask = (m.leftButton.isPressed ? 1 : 0) | (m.rightButton.isPressed ? 2 : 0) | (m.middleButton.isPressed ? 4 : 0);
		if (caught ? way != U.Vector2.zero : at != mouse)
		{
			var d = caught ? new U.Vector2(way.x / s, -way.y / s) : mouse.x < 0 ? U.Vector2.zero : at - mouse;
			mouse = at;
			var e = new InputEventMouseMotion { position = place, global_position = place, relative = Var.V2(d.x, d.y), screen_relative = Var.V2(d.x * s, d.y * s), button_mask = mask };
			if (board != null) With(e);
			Input.parse_input_event(e);
		}
		void Button(ButtonControl b, int index)
		{
			void Send(bool down)
			{
				bool twice = false;
				if (down) { twice = lastButton == index && now - lastClick < .4 && (at - lastAt).magnitude < 6; lastClick = twice ? -1 : now; lastButton = index; lastAt = at; }
				var e = new InputEventMouseButton { button_index = index, pressed = down, position = place, global_position = place, double_click = twice, button_mask = mask };
				if (board != null) With(e);
				Input.parse_input_event(e);
			}
			if (b.wasPressedThisFrame) Send(true);
			if (b.wasReleasedThisFrame) Send(false);
		}
		Button(m.leftButton, 1); Button(m.rightButton, 2); Button(m.middleButton, 3); Button(m.backButton, 8); Button(m.forwardButton, 9);
		float turn = m.scroll.ReadValue().y;
		if (turn != 0)
			for (int i = 0, n = Math.Max(1, Math.Min(8, (int)Math.Round(Math.Abs(turn) / (Math.Abs(turn) >= 60 ? 120 : 1)))); i < n; i++)
				foreach (bool down in new[] { true, false }) Input.parse_input_event(new InputEventMouseButton { button_index = turn > 0 ? 4 : 5, pressed = down, position = place, global_position = place });
	}
}
}
