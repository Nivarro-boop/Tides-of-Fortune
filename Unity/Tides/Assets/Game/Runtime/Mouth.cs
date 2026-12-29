using System;

namespace TidesRuntime
{
/// <summary>A machine that speaks sentences. The drawing side sets Now when it has one.</summary>
public abstract class Mouth
{
	public static Mouth Now;
	/// <summary>Loaded and able to speak.</summary>
	public abstract bool Ready { get; }
	/// <summary>Cannot speak on this computer.</summary>
	public abstract bool Failed { get; }
	/// <summary>Loads in the background.</summary>
	public abstract void Warm();
	/// <summary>Orders a sentence. voice: 0-4 men, 5-9 women, 10 boy, 11 girl, 12 the narrator Corvin; deep 0.95 is a little lower and slower.</summary>
	public abstract int Say(string text, int voice, float deep, bool first);
	/// <summary>True when the order is finished; sound is empty when it failed. Can be asked once.</summary>
	public abstract bool Take(int order, out Var sound);
	public abstract void Drop(int order);
	public abstract void Close();
}

/// <summary>Small differences between people with the same voice, and the same loudness for all.</summary>
public static class Tone
{
	public static float[] Work(float[] w, int rate, float deep) { var y = Brisk(Stretch(w, deep), rate); Level(y, rate); return y; }

	/// <summary>Nobody waits long in the middle of a sentence: pauses above half a second are cut to half a second, silence at both ends almost goes.</summary>
	static float[] Brisk(float[] w, int rate)
	{
		int hop = rate / 100, n = w.Length / hop; if (n < 10) return w;
		var loud = new float[n]; float top = 0;
		for (int i = 0; i < n; i++) { double e = 0; for (int k = 0; k < hop; k++) { float v = w[i * hop + k]; e += v * v; } loud[i] = (float)Math.Sqrt(e / hop); top = Math.Max(top, loud[i]); }
		var r = new System.Collections.Generic.List<float>(w.Length); int join = hop / 2;
		for (int i = 0; i < n;)
		{
			int j = i; while (j < n && loud[j] < .025f * top) j++;
			int still = j - i, stay = Math.Min(still, i == 0 ? 6 : j == n ? 20 : 50);
			if (still > stay)
			{
				// The first half of the pause ends the old sound, the second half leads to the new one. A short fade joins them.
				int a = i == 0 ? 0 : j == n ? stay : stay / 2, b = stay - a, from = r.Count;
				for (int k = i * hop; k < (i + a) * hop; k++) r.Add(w[k]);
				for (int k = 0; k < join && r.Count - 1 - k >= from; k++) r[r.Count - 1 - k] *= k / (float)join;
				for (int k = (j - b) * hop; k < j * hop; k++) r.Add(w[k] * Math.Min(1, (k - (j - b) * hop) / (float)join));
			}
			else for (int k = i * hop; k < j * hop; k++) r.Add(w[k]);
			if (j < n) for (int k = j * hop; k < (j + 1) * hop; k++) r.Add(w[k]);
			i = j + 1;
		}
		return r.ToArray();
	}


	static float[] Stretch(float[] w, float by)
	{
		if (Math.Abs(by - 1) < .004f) return (float[])w.Clone();
		var r = new float[Math.Max(1, (int)(w.Length / by) - 3)];
		for (int i = 0; i < r.Length; i++)
		{
			double p = i * (double)by; int k = (int)p; float t = (float)(p - k);
			float a = w[Math.Max(0, k - 1)], b = w[Math.Min(k, w.Length - 1)], c = w[Math.Min(k + 1, w.Length - 1)], d = w[Math.Min(k + 2, w.Length - 1)];
			r[i] = b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
		}
		return r;
	}

	/// <summary>Same loudness for everybody, tips rounded, ends faded.</summary>
	static void Level(float[] y, int rate)
	{
		double sum = 0; int n = 0;
		foreach (float v in y) if (Math.Abs(v) > .01f) { sum += v * v; n++; }
		float g = n == 0 ? 0 : .15f / (float)Math.Sqrt(sum / n); int soft = Math.Min(y.Length / 2, rate / 80);
		for (int i = 0; i < y.Length; i++)
		{
			float v = y[i] * g, a = Math.Abs(v);
			if (a > .6f) v = Math.Sign(v) * (.6f + .38f * (float)Math.Tanh((a - .6f) / .38f));
			y[i] = v * Math.Min(1, Math.Min(i, y.Length - 1 - i) / (float)soft);
		}
	}
	public static byte[] Bytes(float[] y)
	{
		var b = new byte[y.Length * 2];
		for (int i = 0; i < y.Length; i++) { int v = (int)Math.Round(Math.Max(-1, Math.Min(1, y[i])) * 32767); b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); }
		return b;
	}
}
}
