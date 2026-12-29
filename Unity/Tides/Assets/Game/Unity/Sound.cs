using System;
using System.Collections.Generic;
using TidesRuntime;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Plays the sounds of the game and listens to the microphone.</summary>
public sealed class Sound : Speaker
{
	sealed class Horn { public U.AudioSource source; public Node of; public AudioStream stream; }
	/// <summary>Sound made while playing, such as a spoken sentence. It goes together with its stream.</summary>
	sealed class Tape { public readonly U.AudioClip clip; public Tape(U.AudioClip c) { clip = Attic.Keep(c); } ~Tape() { Attic.Leave(clip); } }
	readonly List<Horn> all = new List<Horn>();
	readonly U.GameObject box;
	U.AudioClip ear;
	int read;
	int rate = 48000;

	public Sound(U.GameObject on) { box = on; AudioStreamOggVorbis.LengthOf = s => { var c = Clip(s); return c ? c.length : 0; }; }
	static U.AudioClip Clip(AudioStream s)
	{
		if (s.body is Tape tape) return tape.clip;
		if (s.body is U.AudioClip have && have) return have;
		U.AudioClip c = null;
		if (s is AudioStreamWAV w)
		{
			var d = (ListB)w.data.O_;
			int channels = w.stereo.Ok ? 2 : 1, wide = w.format.I == AudioStreamWAV.FORMAT_16_BITS ? 2 : 1, n = d.Count / wide;
			if (n < channels) return null;
			var f = new float[n];
			if (wide == 2) for (int i = 0; i < n; i++) f[i] = (short)(d.a[i * 2] | d.a[i * 2 + 1] << 8) / 32768f;
			else for (int i = 0; i < n; i++) f[i] = (sbyte)d.a[i] / 128f;
			c = U.AudioClip.Create("Wave", n / channels, channels, (int)w.mix_rate.I, false);
			c.SetData(f, 0);
			s.body = new Tape(c);
			return c;
		}
		else if (s.resource_path.Str.Length > 0) c = U.Resources.Load<U.AudioClip>(Shelf.Key(s.resource_path.Str));
		s.body = c;
		return c;
	}
	public override void Play(Node player, AudioStream s, double from)
	{
		var c = Clip(s);
		if (!c) return;
		Horn h = null;
		foreach (var k in all) if (k.of == player) { h = k; break; }
		if (h == null) foreach (var k in all) if (k.of == null) { h = k; break; }
		if (h == null)
		{
			if (all.Count > 60) return;
			h = new Horn { source = box.AddComponent<U.AudioSource>() };
			h.source.playOnAwake = false; h.source.spatialBlend = 0; h.source.bypassEffects = h.source.bypassReverbZones = h.source.bypassListenerEffects = true;
			all.Add(h);
		}
		h.of = player; h.stream = s;
		h.source.clip = c;
		h.source.loop = s is AudioStreamOggVorbis o && o.loop.Ok || s is AudioStreamWAV w && w.loop_mode.I != 0;
		Tune(h);
		h.source.Play();
		if (from > .01 && from < c.length) h.source.time = (float)from;
	}
	public override void Stop(Node player)
	{
		foreach (var h in all) if (h.of == player) { h.source.Stop(); h.source.clip = null; h.of = null; h.stream = null; }
	}
	/// <summary>Loudness and side of every sound, once per frame.</summary>
	public void Update() { foreach (var h in all) if (h.of != null) Tune(h); }
	static float Loud(double db) => db <= -79 ? 0 : (float)Math.Min(1, Math.Pow(10, db / 20));
	void Tune(Horn h)
	{
		float volume = 0, side = 0;
		double pitch = 1;
		if (h.of is AudioStreamPlayer flat) { volume = Loud(flat.volume_db.R); pitch = flat.pitch_scale.R; }
		else if (h.of is AudioStreamPlayer3D far)
		{
			pitch = far.pitch_scale.R;
			if (far.inside && (SceneTree.Now.root.O_ as Viewport)?.Eye is Camera3D eye)
			{
				float[] a = far.World, w = eye.World;
				float x = a[9] - w[9], y = a[10] - w[10], z = a[11] - w[11], d = MathF.Sqrt(x * x + y * y + z * z);
				// A source that has just been pooled may be parked at an infinite position.
				// Keep it silent until both transforms have real coordinates again.
				if (!float.IsNaN(d) && !float.IsInfinity(d))
				{
					volume = Math.Min(1, far.Gain(d));
					if (volume > 0 && d > .05f)
						side = (x * w[0] + y * w[3] + z * w[6]) / d * .75f * Math.Min(1, d / 2);
				}
			}
		}
		h.source.volume = volume >= 0 && volume <= 1 ? volume : 0;
		h.source.panStereo = float.IsNaN(side) || float.IsInfinity(side) ? 0 : U.Mathf.Clamp(side, -1, 1);
		h.source.pitch = double.IsNaN(pitch) || double.IsInfinity(pitch) ? 1 : (float)Math.Min(3, Math.Max(.05, pitch));
	}

	// ------------------------------------------------ microphone
	public override bool Listen(bool on)
	{
		if (!on) { if (ear) { U.Microphone.End(null); Bodies.Drop(ear); ear = null; } return true; }
		if (ear) return true;
		if (U.Microphone.devices.Length == 0) return false;
		U.Microphone.GetDeviceCaps(null, out int low, out int high);
		rate = high == 0 ? 48000 : Math.Max(low, Math.Min(high, 48000));
		ear = U.Microphone.Start(null, true, 10, rate);
		read = 0;
		return ear;
	}
	public override double Rate => rate;
	public override int Waiting { get { if (!ear) return 0; int at = U.Microphone.GetPosition(null); return at >= read ? at - read : at + ear.samples - read; } }
	public override F2[] Heard(int n)
	{
		n = Math.Min(n, Waiting);
		if (n <= 0) return new F2[0];
		var f = new float[n * ear.channels];
		ear.GetData(f, read);
		read = (read + n) % ear.samples;
		var r = new F2[n];
		for (int i = 0; i < n; i++) r[i] = new F2(f[i * ear.channels], f[i * ear.channels + ear.channels - 1]);
		return r;
	}
}
}
