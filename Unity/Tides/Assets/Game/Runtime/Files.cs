using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace TidesRuntime
{
/// <summary>Folders behind user:// and res://.</summary>
public static class Files
{
	public static string User = Path.Combine(Path.GetTempPath(), "tides-user");
	public static string Res = Directory.GetCurrentDirectory();
	/// <summary>Folder for the pictures of tests, when they shall not land next to the older ones.</summary>
	public static string Work;
	public static string Real(string p)
	{
		if (Work != null && p.StartsWith("res://.work/", StringComparison.Ordinal)) return Path.Combine(Work, p.Substring(12)).Replace('\\', '/');
		if (p.StartsWith("user://", StringComparison.Ordinal)) return Path.Combine(User, p.Substring(7)).Replace('\\', '/');
		if (p.StartsWith("res://", StringComparison.Ordinal)) return Path.Combine(Res, p.Substring(6)).Replace('\\', '/');
		return p;
	}
	public static byte[] Bytes(string p) { try { p = Real(p); return File.Exists(p) ? File.ReadAllBytes(p) : null; } catch (Exception) { return null; } }
	public static bool Store(string p, byte[] b) { try { File.WriteAllBytes(Real(p), b); return true; } catch (Exception) { return false; } }
}

public sealed class FileAccess : RefCounted
{
	public const long READ = 1, WRITE = 2, READ_WRITE = 3, WRITE_READ = 7, COMPRESSION_FASTLZ = 0, COMPRESSION_DEFLATE = 1, COMPRESSION_ZSTD = 2, COMPRESSION_GZIP = 3;
	FileStream f;
	long error;
	static long last;
	FileAccess(FileStream s) { f = s; }
	public static Var open(Var path, Var mode)
	{
		try
		{
			var p = Files.Real(path.Str);
			long m = mode.I;
			var s = m == READ ? new FileStream(p, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
				: m == READ_WRITE ? new FileStream(p, FileMode.Open, System.IO.FileAccess.ReadWrite, FileShare.Read)
				: new FileStream(p, FileMode.Create, m == WRITE ? System.IO.FileAccess.Write : System.IO.FileAccess.ReadWrite, FileShare.Read);
			last = 0;
			return new FileAccess(s);
		}
		catch (FileNotFoundException) { last = 7; }
		catch (Exception) { last = 12; }
		return default;
	}
	public static Var get_open_error() => last;
	public static Var file_exists(Var path) => File.Exists(Files.Real(path.Str));
	public static Var get_file_as_bytes(Var path) => new ListB(Files.Bytes(path.Str) ?? new byte[0]);
	public static Var get_file_as_string(Var path) { var b = Files.Bytes(path.Str); return b == null ? "" : Encoding.UTF8.GetString(b).TrimStart('\ufeff'); }
	public static Var get_modified_time(Var path) { var p = Files.Real(path.Str); return File.Exists(p) ? new DateTimeOffset(File.GetLastWriteTimeUtc(p)).ToUnixTimeSeconds() : 0; }
	public static Var get_sha256(Var path) { var b = Files.Bytes(path.Str); return b == null ? "" : HashingContext.Hex(HashingContext.Sha(b)); }
	void Do(Action a) { try { a(); } catch (Exception) { error = 1; } }
	public Var get_length() => f.Length;
	public Var get_position() => f.Position;
	public Var eof_reached() => f.Position >= f.Length;
	public Var seek(Var at) { Do(() => f.Seek(at.I, SeekOrigin.Begin)); return default; }
	public Var seek_end() { Do(() => f.Seek(0, SeekOrigin.End)); return default; }
	public Var get_buffer(Var n) { var b = new byte[Math.Max(0, Math.Min(n.I, f.Length - f.Position))]; int at = 0; Do(() => { while (at < b.Length) { int k = f.Read(b, at, b.Length - at); if (k <= 0) break; at += k; } }); return new ListB(b); }
	public Var get_8() => f.ReadByte();
	public Var get_16() { var b = ((ListB)get_buffer(2).O_).a; return b.Length < 2 ? 0 : (long)BitConverter.ToUInt16(b, 0); }
	public Var get_32() { var b = ((ListB)get_buffer(4).O_).a; return b.Length < 4 ? 0 : (long)BitConverter.ToUInt32(b, 0); }
	public Var get_as_text() { Do(() => f.Seek(0, SeekOrigin.Begin)); return Encoding.UTF8.GetString(((ListB)get_buffer(f.Length).O_).a); }
	public Var get_line() { var b = new List<byte>(); int c; while ((c = f.ReadByte()) >= 0 && c != '\n') if (c != '\r') b.Add((byte)c); return Encoding.UTF8.GetString(b.ToArray()); }
	public Var store_buffer(Var b) { var l = (ListB)b.O_; Do(() => f.Write(l.a, 0, l.Count)); return error == 0; }
	public Var store_8(Var v) { Do(() => f.WriteByte((byte)v.I)); return error == 0; }
	public Var store_16(Var v) { Do(() => f.Write(BitConverter.GetBytes((ushort)v.I), 0, 2)); return error == 0; }
	public Var store_32(Var v) { Do(() => f.Write(BitConverter.GetBytes((uint)v.I), 0, 4)); return error == 0; }
	public Var store_string(Var s) { var b = Encoding.UTF8.GetBytes(s.Str); Do(() => f.Write(b, 0, b.Length)); return error == 0; }
	public Var store_line(Var s) => store_string(s.Str + "\n");
	public Var flush() { Do(() => f.Flush(true)); return default; }
	public Var get_error() => error;
	public Var close() { Do(() => f.Dispose()); return default; }
}

public sealed class DirAccess : RefCounted
{
	string at;
	public static Var open(Var p) => Directory.Exists(Files.Real(p.Str)) ? (Var)new DirAccess { at = Files.Real(p.Str) } : default;
	Queue<string> list;
	public Var list_dir_begin() { list = new Queue<string>(); foreach (var a in new Walk(get_directories())) list.Enqueue(a.Str); foreach (var a in new Walk(get_files())) list.Enqueue(a.Str); return 0; }
	public Var get_next() => list != null && list.Count > 0 ? list.Dequeue() : "";
	public Var list_dir_end() { list = null; return default; }
	public Var current_is_dir() => false;
	public Var get_files() => get_files_at(at);
	public Var get_directories() => get_directories_at(at);
	public Var remove(Var n) => remove_absolute(Path.Combine(at, n.Str));
	public Var file_exists(Var n) => File.Exists(Path.Combine(at, n.Str));
	public Var make_dir_recursive(Var n) => make_dir_recursive_absolute(Path.Combine(at, n.Str));
	static Var Try(Action a) { try { a(); return 0; } catch (Exception) { return 1; } }
	public static Var make_dir_recursive_absolute(Var p) => Try(() => Directory.CreateDirectory(Files.Real(p.Str)));
	public static Var dir_exists_absolute(Var p) => Directory.Exists(Files.Real(p.Str));
	public static Var remove_absolute(Var p)
	{
		var r = Files.Real(p.Str);
		return Try(() => { if (File.Exists(r)) File.Delete(r); else if (Directory.Exists(r)) Directory.Delete(r); else throw new IOException(); });
	}
	/// <summary>Renames, replacing an existing target file in one step.</summary>
	public static Var rename_absolute(Var a, Var b)
	{
		string x = Files.Real(a.Str), y = Files.Real(b.Str);
		return Try(() =>
		{
			if (File.Exists(x)) { if (File.Exists(y)) File.Replace(x, y, null); else File.Move(x, y); }
			else Directory.Move(x, y);
		});
	}
	public static Var copy_absolute(Var a, Var b) => Try(() => File.Copy(Files.Real(a.Str), Files.Real(b.Str), true));
	static Var Names(string[] all) { var r = new ListS(); Array.Sort(all, StringComparer.OrdinalIgnoreCase); foreach (var s in all) r.Add(Path.GetFileName(s)); return r; }
	public static Var get_files_at(Var p) { try { return Names(Directory.GetFiles(Files.Real(p.Str))); } catch (Exception) { return new ListS(); } }
	public static Var get_directories_at(Var p) { try { return Names(Directory.GetDirectories(Files.Real(p.Str))); } catch (Exception) { return new ListS(); } }
}

public static class ProjectSettings
{
	public static string Version = "2.2.0";
	public static Func<string, Var> Setting = n => n == "application/config/version" ? Version : n == "application/config/name" ? "Tides of Fortune" : default(Var);
	public static Var globalize_path(Var p) => Files.Real(p.Str);
	public static Var get_setting(Var name) => Setting(name.Str);
	public static Var get_setting(Var name, Var other) { Var v = Setting(name.Str); return v.K_ == Var.NIL ? other : v; }
}

public static class ResourceLoader
{
	/// <summary>Loads everything that is not a script; set by the engine part.</summary>
	public static Func<string, Var> Source = p => default;
	public static Func<string, bool> Known = p => false;
	public static Var load(Var path)
	{
		Var c = Classes.Path(path.Str);
		return c.K_ != Var.NIL ? c : Source(path.Str);
	}
	public static Var exists(Var path) => Classes.Path(path.Str).K_ != Var.NIL || Known(path.Str);
}

public static class Time
{
	static readonly Stopwatch clock = Stopwatch.StartNew();
	public static Var get_ticks_msec() => clock.ElapsedMilliseconds;
	public static Var get_ticks_usec() => (long)(clock.ElapsedTicks * 1e6 / Stopwatch.Frequency);
	public static Var get_unix_time_from_system() => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
	public static Var get_datetime_string_from_system() => get_datetime_string_from_system(false, false);
	public static Var get_datetime_string_from_system(Var utc) => get_datetime_string_from_system(utc, false);
	public static Var get_datetime_string_from_system(Var utc, Var space) => (utc.Ok ? DateTime.UtcNow : DateTime.Now).ToString(space.Ok ? "yyyy-MM-dd HH:mm:ss" : "yyyy-MM-ddTHH:mm:ss");
	static Var Parts(DateTime t) => G.D("year", t.Year, "month", t.Month, "day", t.Day, "weekday", (int)t.DayOfWeek, "hour", t.Hour, "minute", t.Minute, "second", t.Second);
	public static Var get_datetime_dict_from_system() => Parts(DateTime.Now);
	public static Var get_datetime_dict_from_unix_time(Var t) => Parts(new DateTime(1970, 1, 1).AddSeconds(t.R));
	public static Var get_time_zone_from_system() => G.D("bias", (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes, "name", TimeZoneInfo.Local.StandardName);
}

public static class OS
{
	/// <summary>Arguments after "--" on the command line.</summary>
	public static string[] Args = new string[0];
	public static string Executable = "";
	public static Var low_processor_usage_mode = false, low_processor_usage_mode_sleep_usec = 6900;
	static readonly bool Mac = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX);
	public static Func<string, bool> Feature = n => n == (Mac ? "macos" : "windows") || n == "pc";
	public static Var get_cmdline_user_args() => new ListS((string[])Args.Clone());
	public static Var get_environment(Var n) => System.Environment.GetEnvironmentVariable(n.Str) ?? "";
	public static Var has_environment(Var n) => System.Environment.GetEnvironmentVariable(n.Str) != null;
	public static Var get_executable_path() => Executable.Replace('\\', '/');
	public static Var get_process_id() => Process.GetCurrentProcess().Id;
	public static Var get_static_memory_usage() => GC.GetTotalMemory(false);
	public static Var get_processor_count() => System.Environment.ProcessorCount;
	public static Var get_name() => Mac ? "macOS" : "Windows";
	public static Var get_processor_name() => System.Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "";
	public static Var get_locale() => System.Globalization.CultureInfo.CurrentUICulture.Name.Replace('-', '_');
	public static Var get_user_data_dir() => Files.User.Replace('\\', '/');
	public static Var has_feature(Var n) => Feature(n.Str);
	public static Var delay_msec(Var n) { System.Threading.Thread.Sleep((int)n.I); return default; }
	static readonly ConcurrentDictionary<long, Process> children = new ConcurrentDictionary<long, Process>();
	public static Var is_process_running(Var id)
	{
		try { if (children.TryGetValue(id.I, out var c)) return !c.HasExited; using (var p = Process.GetProcessById((int)id.I)) return !p.HasExited; }
		catch (Exception) { return false; }
	}
	static string Quote(string a) => a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '"', '\n' }) < 0 ? a : "\"" + System.Text.RegularExpressions.Regex.Replace(a, "(\\\\*)(\"|$)", m => m.Groups[1].Value + m.Groups[1].Value + (m.Groups[2].Value == "\"" ? "\\\"" : "")) + "\"";
	static ProcessStartInfo Info(in Var path, in Var args)
	{
		var b = new StringBuilder();
		foreach (var a in new Walk(args)) b.Append(b.Length > 0 ? " " : "").Append(Quote(a.Str));
		return new ProcessStartInfo(path.Str, b.ToString()) { UseShellExecute = false, CreateNoWindow = true };
	}
	public static Var create_process(Var path, Var args) => create_process(path, args, false);
	public static Var create_process(Var path, Var args, Var console)
	{
		try { var p = Process.Start(Info(path, args)); children[p.Id] = p; return p.Id; }
		catch (Exception) { return -1; }
	}
	public static Var execute(Var path, Var args, Var output)
	{
		try
		{
			var i = Info(path, args);
			i.RedirectStandardOutput = true;
			using (var p = Process.Start(i)) { var s = p.StandardOutput.ReadToEnd(); p.WaitForExit(); output.List?.Add(s); return p.ExitCode; }
		}
		catch (Exception) { return -1; }
	}
	/// <summary>Starts a helper program and gives access to its input and output.</summary>
	public static Var execute_with_pipe(Var path, Var args) => execute_with_pipe(path, args, true);
	public static Var execute_with_pipe(Var path, Var args, Var blocking)
	{
		try
		{
			var i = Info(path, args);
			i.RedirectStandardInput = i.RedirectStandardOutput = i.RedirectStandardError = true;
			var p = Process.Start(i);
			children[p.Id] = p;
			return G.D("pid", p.Id, "stdio", new Pipe(p.StandardOutput.BaseStream, p.StandardInput.BaseStream), "stderr", new Pipe(p.StandardError.BaseStream, null));
		}
		catch (Exception) { return new Dict(); }
	}
	public static Var kill(Var id) { try { if (children.TryGetValue(id.I, out var c) && !c.HasExited) c.Kill(); return 0; } catch (Exception) { return 1; } }
	public static Var shell_open(Var uri) { try { Process.Start(new ProcessStartInfo(uri.Str) { UseShellExecute = true }); return 0; } catch (Exception) { return 1; } }
	public static Var get_keycode_string(Var k) => KeyNames.Of(k.I);
	public static Var get_system_font_path(Var n) => "";
}

/// <summary>Input and output of a helper program. Reading never waits.</summary>
public sealed class Pipe : RefCounted
{
	readonly Stream from, to;
	readonly Queue<byte> got = new Queue<byte>();
	public Pipe(Stream read, Stream write)
	{
		from = read; to = write;
		new System.Threading.Thread(() =>
		{
			var b = new byte[4096];
			try { int n; while ((n = from.Read(b, 0, b.Length)) > 0) lock (got) for (int i = 0; i < n; i++) got.Enqueue(b[i]); }
			catch (Exception) { }
		}) { IsBackground = true }.Start();
	}
	public Var get_buffer(Var n) { lock (got) { var b = new byte[Math.Min(n.I, got.Count)]; for (int i = 0; i < b.Length; i++) b[i] = got.Dequeue(); return new ListB(b); } }
	public Var store_buffer(Var b) { var l = (ListB)b.O_; try { to.Write(l.a, 0, l.Count); return true; } catch (Exception) { return false; } }
	public Var flush() { try { to?.Flush(); } catch (Exception) { } return default; }
	public Var close() { try { to?.Dispose(); } catch (Exception) { } return default; }
}

public static class KeyNames
{
	static readonly Dictionary<long, string> special = new Dictionary<long, string> {
		{ 32, "Space" }, { 4194305, "Escape" }, { 4194306, "Tab" }, { 4194308, "Backspace" }, { 4194309, "Enter" }, { 4194310, "Kp Enter" }, { 4194311, "Insert" }, { 4194312, "Delete" },
		{ 4194317, "Home" }, { 4194318, "End" }, { 4194319, "Left" }, { 4194320, "Up" }, { 4194321, "Right" }, { 4194322, "Down" }, { 4194323, "PageUp" }, { 4194324, "PageDown" },
		{ 4194325, "Shift" }, { 4194326, "Ctrl" }, { 4194328, "Alt" }, { 4194329, "CapsLock" } };
	public static string Of(long k)
	{
		if (special.TryGetValue(k, out var s)) return s;
		if (k >= 4194332 && k <= 4194366) return "F" + (k - 4194331);
		return k > 32 && k < 0x10000 ? ((char)k).ToString().ToUpperInvariant() : "";
	}
}

/// <summary>Background jobs.</summary>
public static class WorkerThreadPool
{
	static long counter;
	static readonly ConcurrentDictionary<long, System.Threading.Tasks.Task> jobs = new ConcurrentDictionary<long, System.Threading.Tasks.Task>();
	public static Var add_task(Var f) => add_task(f, false, "");
	public static Var add_task(Var f, Var high) => add_task(f, high, "");
	public static Var add_task(Var f, Var high, Var name)
	{
		long id = Interlocked.Increment(ref counter);
		var n = (Fn)f.O_;
		jobs[id] = System.Threading.Tasks.Task.Run(() => { try { n.Call(); } catch (Exception e) { G.Err("SCRIPT ERROR: " + e); G.Faults++; } });
		return id;
	}
	public static Var is_task_completed(Var id) => !jobs.TryGetValue(id.I, out var t) || t.IsCompleted;
	public static Var wait_for_task_completion(Var id) { if (jobs.TryRemove(id.I, out var t)) { t.Wait(); return 0; } return 31; }
}

public sealed class Thread : RefCounted
{
	public const long PRIORITY_LOW = 0, PRIORITY_NORMAL = 1, PRIORITY_HIGH = 2;
	System.Threading.Thread t;
	Var result;
	public Var start(Var f) => start(f, 1);
	public Var start(Var f, Var priority)
	{
		var n = (Fn)f.O_;
		t = new System.Threading.Thread(() => { try { result = n.Call(); } catch (Exception e) { G.Err("SCRIPT ERROR: " + e); G.Faults++; } }) { IsBackground = true };
		t.Start();
		return 0;
	}
	public Var is_started() => t != null;
	public Var is_alive() => t != null && t.IsAlive;
	public Var wait_to_finish() { t?.Join(); t = null; return result; }
}

public sealed class Mutex : RefCounted
{
	readonly object o = new object();
	public Var @lock() { Monitor.Enter(o); return default; }
	public Var unlock() { Monitor.Exit(o); return default; }
	public Var try_lock() => Monitor.TryEnter(o);
}

public static class Engine
{
	public static Obj Loop;
	public static double Fps = 60;
	public static Var max_fps = 0, physics_ticks_per_second = 60, max_physics_steps_per_frame = 8, time_scale = 1.0;
	public static long Frames;
	/// <summary>Seconds since the start, for everything that only looks alive.</summary>
	public static double Clock;
	public static Var get_main_loop() => Loop;
	public static Var get_frames_per_second() => Fps;
	public static Var get_process_frames() => Frames;
	public static Var get_physics_frames() => Frames;
	public static Var get_physics_interpolation_fraction() => Between;
	/// <summary>Share of the running physics step that has passed, 0 to 1.</summary>
	public static double Between;
	public static Var get_version_info() => G.D("string", "Unity 6000.7.1f1", "major", 6000, "minor", 7);
	public static Var is_editor_hint() => false;
}
}
