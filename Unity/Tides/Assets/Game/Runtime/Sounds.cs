using System;
using System.IO;

namespace TidesRuntime
{
public class AudioStream : Resource
{
	/// <summary>Object of the sounding side.</summary>
	internal object body;
	public virtual Var get_length() => 0.0;
}
/// <summary>Music or noise from a file.</summary>
public class AudioStreamOggVorbis : AudioStream
{
	public Var loop = false, loop_offset = 0.0;
	double length = -1;
	/// <summary>Seconds of an imported sound, when the sounding side keeps the files itself.</summary>
	public static Func<AudioStream, double> LengthOf;
	/// <summary>The last page of the file carries the number of samples.</summary>
	public override Var get_length()
	{
		if (length >= 0) return length;
		if (LengthOf != null) return length = LengthOf(this);
		length = 0;
		var b = Files.Bytes(resource_path.Str);
		if (b == null) return length;
		int rate = 0;
		for (int i = 0; i < Math.Min(b.Length - 24, 400); i++) if (b[i] == 1 && b[i + 1] == 'v' && b[i + 2] == 'o' && b[i + 3] == 'r' && b[i + 4] == 'b') { rate = BitConverter.ToInt32(b, i + 12); break; }
		for (int i = b.Length - 27; i >= 0 && rate > 0; i--) if (b[i] == 'O' && b[i + 1] == 'g' && b[i + 2] == 'g' && b[i + 3] == 'S') { length = (double)BitConverter.ToInt64(b, i + 6) / rate; break; }
		return length;
	}
}
/// <summary>Uncompressed sound, 16 bits per value.</summary>
public class AudioStreamWAV : AudioStream
{
	public const long FORMAT_8_BITS = 0, FORMAT_16_BITS = 1, LOOP_DISABLED = 0, LOOP_FORWARD = 1;
	public Var format = 0, mix_rate = 44100, stereo = false, data = new ListB(), loop_mode = 0;
	public override Var get_length() => data.List.Count / (mix_rate.R * (format.I == 1 ? 2 : 1) * (stereo.Ok ? 2 : 1));
	public Var save_to_wav(Var path)
	{
		var l = (ListB)data.O_;
		int channels = stereo.Ok ? 2 : 1, bits = format.I == 1 ? 16 : 8, rate = (int)mix_rate.I;
		var m = new MemoryStream();
		var w = new BinaryWriter(m);
		w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + l.Count); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
		w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * bits / 8); w.Write((short)(channels * bits / 8)); w.Write((short)bits);
		w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(l.Count); w.Write(l.a, 0, l.Count);
		return Files.Store(path.Str, m.ToArray()) ? 0 : 1;
	}
	public static Var load_from_file(Var path)
	{
		var b = Files.Bytes(path.Str);
		if (b == null || b.Length < 44 || b[0] != 'R' || b[8] != 'W') return default;
		var s = new AudioStreamWAV { resource_path = path };
		for (int i = 12; i + 8 <= b.Length;)
		{
			int n = BitConverter.ToInt32(b, i + 4);
			if (b[i] == 'f' && b[i + 1] == 'm') { s.stereo = BitConverter.ToInt16(b, i + 10) == 2; s.mix_rate = BitConverter.ToInt32(b, i + 12); s.format = BitConverter.ToInt16(b, i + 22) == 16 ? FORMAT_16_BITS : FORMAT_8_BITS; }
			else if (b[i] == 'd' && b[i + 1] == 'a') { n = Math.Min(n < 0 ? int.MaxValue : n, b.Length - i - 8); var p = new byte[n]; Buffer.BlockCopy(b, i + 8, p, 0, n); s.data = new ListB(p); break; }
			i += 8 + n + (n & 1);
		}
		return s;
	}
}

/// <summary>Sounding side; the base keeps time only.</summary>
public class Speaker
{
	public virtual void Play(Node player, AudioStream s, double from) { }
	public virtual void Stop(Node player) { }
	/// <summary>Microphone: true when it could be opened.</summary>
	public virtual bool Listen(bool on) => false;
	public virtual int Waiting => 0;
	public virtual F2[] Heard(int n) => new F2[0];
	public virtual double Rate => 48000;
}
public static class AudioServer
{
	public static Speaker At = new Speaker();
	public static Var set_input_device_active(Var on) => At.Listen(on.Ok) || !on.Ok ? 0 : 1;
	public static Var get_input_frames_available() => At.Waiting;
	public static Var get_input_frames(Var n) { var l = new List2(); l.Take(At.Heard((int)n.I)); return l; }
	public static Var get_input_mix_rate() => At.Rate;
	public static Var get_mix_rate() => 48000.0;
	public static Var get_input_device_list() => new ListS(new[] { "Default" });
}

/// <summary>Shared by both players: what sounds since when.</summary>
sealed class Voice
{
	readonly Node owner;
	internal AudioStream stream;
	internal bool on;
	internal double at;
	internal double pitch = 1;
	internal Voice(Node n) { owner = n; }
	internal void Play(double from) { if (stream == null) return; on = true; at = from; AudioServer.At.Play(owner, stream, from); }
	internal void Stop() { if (!on) return; on = false; AudioServer.At.Stop(owner); }
	/// <summary>True when the sound just ended.</summary>
	internal bool Step(double dt)
	{
		if (!on) return false;
		at += dt * pitch;
		double l = stream.get_length().R;
		bool round = stream is AudioStreamOggVorbis o && o.loop.Ok || stream is AudioStreamWAV w && w.loop_mode.I != 0;
		if (at < l) return false;
		if (round && l > 0) { at %= l; return false; }
		on = false;
		AudioServer.At.Stop(owner);
		return true;
	}
}
public class AudioStreamPlayer : Node
{
	readonly Voice v;
	internal object body;
	public Var volume_db = 0.0, bus = "Master", autoplay = false, finished = new Signal("finished"), max_polyphony = 1;
	public AudioStreamPlayer() { v = new Voice(this); hooks |= Hook.process; }
	public Var stream { get => v.stream; set { if (v.stream != value.O_) Halt(); v.stream = value.O_ as AudioStream; } }
	public Var pitch_scale { get => v.pitch; set => v.pitch = value.R; }
	public Var playing { get => v.on; set { if (value.Ok) play(); else stop(); } }
	void Halt() => v.Stop();
	public Var play() => play(0.0);
	public Var play(Var from) { if (inside) v.Play(from.R); return default; }
	public Var stop() { v.Stop(); return default; }
	public Var get_playback_position() => v.at;
	public override Var _process(Var dt) { if (v.Step(dt.R)) ((Signal)finished.O_).emit(); return default; }
	protected override void Left() { v.Stop(); base.Left(); }
}
/// <summary>Sound with a place in the world.</summary>
public class AudioStreamPlayer3D : Node3D
{
	public const long ATTENUATION_INVERSE_DISTANCE = 0, ATTENUATION_INVERSE_SQUARE_DISTANCE = 1, ATTENUATION_LOGARITHMIC = 2, ATTENUATION_DISABLED = 3;
	readonly Voice v;
	public Var volume_db = 0.0, bus = "Master", autoplay = false, finished = new Signal("finished"), max_polyphony = 1, unit_size = 10.0, max_db = 3.0, max_distance = 0.0, panning_strength = 1.0, attenuation_model = 0, attenuation_filter_cutoff_hz = 5000.0, attenuation_filter_db = -24.0, area_mask = 1;
	public AudioStreamPlayer3D() { v = new Voice(this); hooks |= Hook.process; }
	public Var stream { get => v.stream; set { if (v.stream != value.O_) v.Stop(); v.stream = value.O_ as AudioStream; } }
	public Var pitch_scale { get => v.pitch; set => v.pitch = value.R; }
	public Var playing { get => v.on; set { if (value.Ok) play(); else stop(); } }
	public Var play() => play(0.0);
	public Var play(Var from) { if (inside) v.Play(from.R); return default; }
	public Var stop() { v.Stop(); return default; }
	public Var get_playback_position() => v.at;
	public override Var _process(Var dt) { if (v.Step(dt.R)) ((Signal)finished.O_).emit(); return default; }
	protected override void Left() { v.Stop(); base.Left(); }
	/// <summary>Loudness at a distance, 0 to about 1.4.</summary>
	internal float Gain(float distance)
	{
		double u = unit_size.R, m = max_distance.R, d = Math.Max(distance, .001), db;
		if (m > 0 && d > m) return 0;
		switch (attenuation_model.I)
		{
			case ATTENUATION_INVERSE_DISTANCE: db = 20 * Math.Log10(1 / (d / u + 1e-5)); break;
			case ATTENUATION_INVERSE_SQUARE_DISTANCE: db = 20 * Math.Log10(1 / (d / u * d / u + 1e-5)); break;
			case ATTENUATION_LOGARITHMIC: db = -20 * Math.Log(d / u + 1e-5); break;
			default: db = 0; break;
		}
		double g = Math.Pow(10, Math.Min(db + volume_db.R, max_db.R) / 20);
		if (m > 0) g *= Math.Max(0, 1 - d / m);
		return (float)g;
	}
}
}
