using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using TidesRuntime;
using Microsoft.ML.OnnxRuntime;
using Thread = System.Threading.Thread;
using AutoResetEvent = System.Threading.AutoResetEvent;
using ThreadPriority = System.Threading.ThreadPriority;

namespace Tides.View
{
/// <summary>Speaks German with the voice model Pocket TTS (Kyutai, CC-BY-4.0) on the processor, in a thread of its own. Nothing leaves the computer.
/// The thought model turns words into one small sound picture after the other, the throat turns these pictures into sound. Voices come from tools/voice/cast.py.</summary>
public sealed class Speech : Mouth
{
	const int RATE = 24000, WIDE = 1024, SLIM = 32, LONGEST = 50, BYTES = 4;
	const float HEAT = .7f;
	sealed class Order { public int id, voice; public string text; public float deep; public bool first; }
	readonly LinkedList<Order> open = new LinkedList<Order>();
	readonly Dictionary<int, byte[]> done = new Dictionary<int, byte[]>();
	readonly HashSet<int> dropped = new HashSet<int>();
	readonly AutoResetEvent bell = new AutoResetEvent(false);
	readonly string folder;
	Thread thread;
	int count;
	volatile bool ready, failed, closing;
	InferenceSession words, thought, flow, throat;
	readonly Dictionary<string, (int, float)> pieces = new Dictionary<string, (int, float)>();
	int longest;
	float worst;
	float[][] speakers;
	// The state of the thought model right after it has heard the voice of a person. Only of the last one, it is 50 MB big.
	OrtValue[] person;
	int who = -1;

	public Speech(string folder) { this.folder = folder; }
	public static void Install() { string f = Files.Real("res://assets/voice"); if (File.Exists(Path.Combine(f, "throat.onnx"))) Now = new Speech(f); }
	public override bool Ready => ready;
	public override bool Failed => failed;

	public override void Warm()
	{
		if (thread != null || closing) return;
		thread = new Thread(Run) { IsBackground = true, Name = "Speech", Priority = ThreadPriority.BelowNormal };
		thread.Start();
	}
	public override int Say(string text, int voice, float deep, bool first)
	{
		Warm();
		lock (open)
		{
			var o = new Order { id = ++count, text = text, voice = voice, deep = deep, first = first };
			// Sentences of a talk pass the calls of the street.
			var at = open.First; while (at != null && (at.Value.first || !first)) at = at.Next;
			if (at == null) open.AddLast(o); else open.AddBefore(at, o);
			bell.Set();
			return o.id;
		}
	}
	public override bool Take(int id, out Var sound)
	{
		sound = default;
		lock (open)
		{
			if (failed) return true;
			if (!done.TryGetValue(id, out var b)) return false;
			done.Remove(id);
			if (b != null) sound = new AudioStreamWAV { format = AudioStreamWAV.FORMAT_16_BITS, mix_rate = RATE, data = new ListB(b) };
			return true;
		}
	}
	public override void Drop(int id)
	{
		lock (open)
		{
			if (done.Remove(id)) return;
			for (var n = open.First; n != null; n = n.Next) if (n.Value.id == id) { open.Remove(n); return; }
			dropped.Add(id);
		}
	}
	public override void Close()
	{
		closing = true; bell.Set();
		if (thread != null && thread.Join(4000)) { Free(person); foreach (var s in new[] { words, thought, flow, throat }) s?.Dispose(); }
	}

	void Run()
	{
		var w = Stopwatch.StartNew();
		try
		{
			using (var o = new SessionOptions())
			{
				// A quarter of the cores at most, and they sleep while they wait: the picture must stay smooth.
				o.IntraOpNumThreads = Math.Max(1, Math.Min(4, System.Environment.ProcessorCount / 4)); o.InterOpNumThreads = 1;
				o.AddSessionConfigEntry("session.intra_op.allow_spinning", "0");
				o.LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR;
				InferenceSession Open(string n) => new InferenceSession(Path.Combine(folder, n + ".onnx"), o);
				words = Open("words"); thought = Open("thought"); flow = Open("flow"); throat = Open("throat");
			}
			using (var f = new BinaryReader(File.OpenRead(Path.Combine(folder, "letters.bin"))))
				for (int i = 0, n = f.ReadInt32(); i < n; i++)
				{
					float score = f.ReadSingle(); int kind = f.ReadByte(); string piece = Encoding.UTF8.GetString(f.ReadBytes(f.ReadByte()));
					if (kind != 1) continue;
					pieces[piece] = (i, score); longest = Math.Max(longest, piece.Length); worst = Math.Min(worst, score);
				}
			using (var f = new BinaryReader(File.OpenRead(Path.Combine(folder, "speakers.bin"))))
			{
				speakers = new float[f.ReadInt32()][];
				for (int i = 0; i < speakers.Length; i++) { var b = f.ReadBytes(f.ReadInt32() * WIDE * 4); speakers[i] = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, speakers[i], 0, b.Length); }
			}
			ready = true;
			G.Out("VOICE ready in " + w.ElapsedMilliseconds + " ms");
		}
		catch (Exception e) { failed = true; G.Out("VOICE missing: " + e.Message); return; }
		while (!closing)
		{
			Order o = null;
			lock (open) if (open.Count > 0) { o = open.First.Value; open.RemoveFirst(); }
			if (o == null) { bell.WaitOne(500); continue; }
			byte[] sound = null;
			try
			{
				w.Restart();
				// Short exclamations are clearer with a natural stop instead of a shouted ending.
				string spoken = o.text.Length <= 24 && o.text.EndsWith("!", StringComparison.Ordinal)
					? o.text.TrimEnd('!') + "." : o.text;
				int voice = Math.Min(o.voice, speakers.Length - 1);
				var f = Speak(spoken, voice, Seed(spoken));
				if (f != null) f = Tone.Work(f, RATE, o.deep);
				// Sometimes the model stops after just the initial breath. Measure after trimming.
				if (!closing && spoken.Length <= 36 && (f == null || f.Length < RATE * .031 * spoken.Length))
				{
					string retry = spoken == o.text ? spoken.TrimEnd('.', '!') + "!" : o.text;
					var second = Speak(retry, voice, Seed(retry));
					if (second != null) f = Tone.Work(second, RATE, o.deep);
				}
				if (f != null && f.Length > 0) { sound = Tone.Bytes(f); G.Out("VOICE " + o.id + " " + (f.Length / (float)RATE).ToString("0.0") + " s in " + w.ElapsedMilliseconds + " ms"); }
			}
			catch (Exception e) { G.Out("VOICE failed: " + e.Message); }
			lock (open) if (!dropped.Remove(o.id)) done[o.id] = sound;
		}
	}

	static int Seed(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h; } }

	/// <summary>Text the way it is spoken: numbers as words, no signs that nobody can say.</summary>
	public static string Clean(string s)
	{
		s = s.Normalize(NormalizationForm.FormC);
		var b = new StringBuilder();
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			if (c >= '0' && c <= '9')
			{
				long n = 0; int k = i;
				for (; k < s.Length && n < 100000000; k++) { if (s[k] >= '0' && s[k] <= '9') n = n * 10 + s[k] - '0'; else if (s[k] != '.' || k + 3 >= s.Length || !char.IsDigit(s[k + 1]) || !char.IsDigit(s[k + 2]) || !char.IsDigit(s[k + 3])) break; }
				if (b.Length > 0 && char.IsLetter(b[b.Length - 1])) b.Append(' ');
				b.Append(Number(n, k + 1 < s.Length && s[k] == ' ' && char.IsLetter(s[k + 1])));
				if (k < s.Length && char.IsLetter(s[k])) b.Append(' ');
				i = k - 1; continue;
			}
			if (c == ';') c = ',';
			else if (c == '%') { b.Append(" Prozent"); continue; }
			else if (c == '&') { b.Append("und"); continue; }
			else if (c == '\u2026') { b.Append("..."); continue; }
			else if (c == '\u2010' || c == '\u2011') c = '-';
			else if (c == '\u2013' || c == '\u2014') { while (b.Length > 0 && b[b.Length - 1] == ' ') b.Length--; c = ','; }
			else if (c == '\u2019') c = '\'';
			else if ("\u201c\u201d\u201e\u00ab\u00bb\"".IndexOf(c) >= 0) continue;
			else if ("_[]()|/#\\*<>~^\u00b7".IndexOf(c) >= 0 || char.IsControl(c)) c = ' ';
			else if (char.IsSurrogate(c) || c >= '\u2190' && c <= '\u2bff') continue;
			if (c == ' ' && (b.Length == 0 || b[b.Length - 1] == ' ')) continue;
			if (".,!?:".IndexOf(c) >= 0 && b.Length > 0 && b[b.Length - 1] == ' ') b.Length--;
			b.Append(c);
		}
		while (b.Length > 0 && b[b.Length - 1] == ' ') b.Length--;
		if (b.Length == 0) return "";
		b[0] = char.ToUpperInvariant(b[0]);
		if (char.IsLetterOrDigit(b[b.Length - 1])) b.Append('.');
		return b.ToString();
	}

	static readonly string[] SMALL = "null eins zwei drei vier fünf sechs sieben acht neun zehn elf zwölf dreizehn vierzehn fünfzehn sechzehn siebzehn achtzehn neunzehn".Split(' '), TENS = "- - zwanzig dreißig vierzig fünfzig sechzig siebzig achtzig neunzig".Split(' ');
	/// <summary>Number in words. With a word behind it 1 is "ein".</summary>
	public static string Number(long n, bool more)
	{
		if (n >= 1000000) { long m = n / 1000000, r = n % 1000000; return (m == 1 ? "eine Million" : Number(m, true) + " Millionen") + (r > 0 ? " " + Number(r, more) : ""); }
		if (n >= 1000) { long r = n % 1000; return Number(n / 1000, true) + "tausend" + (r > 0 ? Number(r, more) : ""); }
		if (n >= 100) { long r = n % 100; return (n < 200 ? "ein" : SMALL[n / 100]) + "hundert" + (r > 0 ? Number(r, more) : ""); }
		if (n >= 20) return (n % 10 == 0 ? "" : (n % 10 == 1 ? "ein" : SMALL[n % 10]) + "und") + TENS[n / 10];
		return n == 1 && more ? "ein" : SMALL[n];
	}

	/// <summary>Splits text into the pieces the model knows, the most likely way (unigram). Letters it does not know become bytes.</summary>
	public long[] Spell(string text)
	{
		string s = "\u2581" + text.Replace(' ', '\u2581');
		int n = s.Length; var best = new double[n + 1]; var from = new int[n + 1]; var id = new int[n + 1];
		for (int i = 1; i <= n; i++) best[i] = double.NegativeInfinity;
		for (int i = 0; i < n; i++)
		{
			bool alone = false;
			for (int k = 1; k <= longest && i + k <= n; k++)
				if (pieces.TryGetValue(s.Substring(i, k), out var p)) { alone |= k == 1; if (best[i] + p.Item2 > best[i + k]) { best[i + k] = best[i] + p.Item2; from[i + k] = i; id[i + k] = p.Item1; } }
			if (!alone && best[i] + worst - 10 > best[i + 1]) { best[i + 1] = best[i] + worst - 10; from[i + 1] = i; id[i + 1] = -1; }
		}
		var r = new List<long>();
		for (int i = n; i > 0; i = from[i])
			if (id[i] >= 0) r.Add(id[i]);
			else { var b = Encoding.UTF8.GetBytes(s.Substring(from[i], i - from[i])); for (int k = b.Length - 1; k >= 0; k--) r.Add(BYTES + b[k]); }
		r.Reverse();
		return r.ToArray();
	}

	/// <summary>Parts of at most fifty pieces, cut at the ends of sentences, else at commas.</summary>
	List<string> Parts(string text)
	{
		var r = new List<string>();
		if (Spell(text).Length <= LONGEST) { r.Add(text); return r; }
		foreach (string marks in new[] { ".!?", ",:" })
		{
			var cuts = new List<string>(); int from = 0;
			for (int i = 0; i + 1 < text.Length; i++) if (marks.IndexOf(text[i]) >= 0 && text[i + 1] == ' ') { cuts.Add(text.Substring(from, i + 1 - from)); from = i + 2; }
			cuts.Add(text.Substring(from));
			if (cuts.Count == 1) continue;
			string now = "";
			foreach (string c in cuts)
			{
				string more = now == "" ? c : now + " " + c;
				if (now != "" && Spell(more).Length > LONGEST) { r.AddRange(Parts(now)); now = c; } else now = more;
			}
			if (now == text) break;
			r.AddRange(Parts(now)); return r;
		}
		r.Add(text); return r;
	}

	static void Free(IEnumerable<OrtValue> v) { if (v != null) foreach (var o in v) o?.Dispose(); }
	static OrtValue Of(float[] a, params long[] dims) => a.Length > 0 ? OrtValue.CreateTensorValueFromMemory(a, dims) : OrtValue.CreateAllocatedTensorValue(OrtAllocator.DefaultInstance, Microsoft.ML.OnnxRuntime.Tensors.TensorElementType.Float, dims);

	/// <summary>Empty memory of a model: every input called state_ in the shape the model asks for.</summary>
	static OrtValue[] Blank(InferenceSession s, float fill)
	{
		var r = new OrtValue[s.InputNames.Count(n => n.StartsWith("state_", StringComparison.Ordinal))];
		for (int i = 0; i < r.Length; i++)
		{
			var m = s.InputMetadata["state_" + i]; var dims = m.Dimensions.Select(d => (long)d).ToArray(); int size = 1; foreach (long d in dims) size *= (int)d;
			if (m.ElementDataType == Microsoft.ML.OnnxRuntime.Tensors.TensorElementType.Bool) { var a = new bool[size]; for (int k = 0; k < size; k++) a[k] = true; r[i] = OrtValue.CreateTensorValueFromMemory(a, dims); }
			else if (m.ElementDataType == Microsoft.ML.OnnxRuntime.Tensors.TensorElementType.Int64) r[i] = OrtValue.CreateTensorValueFromMemory(new long[size], dims);
			else { var a = new float[size]; if (fill != 0) for (int k = 0; k < size; k++) a[k] = fill; r[i] = Of(a, dims); }
		}
		return r;
	}

	/// <summary>One step of a model with memory. Returns what it says and puts the new memory into state. The old memory is freed unless it is still needed.</summary>
	static float[][] Step(InferenceSession s, ref OrtValue[] state, bool keep, params (string, OrtValue)[] with)
	{
		int n = state.Length; var names = new List<string>(); var values = new List<OrtValue>();
		foreach (var (name, v) in with) { names.Add(name); values.Add(v); }
		for (int i = 0; i < n; i++) { names.Add("state_" + i); values.Add(state[i]); }
		var said = s.OutputNames.Where(o => !o.StartsWith("out_state_", StringComparison.Ordinal)).ToArray();
		var ask = said.Concat(Enumerable.Range(0, n).Select(i => "out_state_" + i)).ToArray();
		using (var o = new RunOptions())
		{
			var r = s.Run(o, names, values, ask);
			var told = new float[said.Length][];
			for (int i = 0; i < told.Length; i++) { told[i] = r[i].GetTensorDataAsSpan<float>().ToArray(); r[i].Dispose(); }
			if (!keep) Free(state);
			state = new OrtValue[n]; for (int i = 0; i < n; i++) state[i] = r[said.Length + i];
			return told;
		}
	}

	float[] Speak(string text, int voice, int seed)
	{
		text = Clean(text);
		if (text.Length < 2) return null;
		if (who != voice)
		{
			Free(person); person = null; who = -1;
			var state = Blank(thought, float.NaN);
			using (var none = Of(new float[0], 1, 0, SLIM)) using (var heard = Of(speakers[voice], 1, speakers[voice].Length / WIDE, WIDE)) Step(thought, ref state, false, ("sequence", none), ("text_embeddings", heard));
			person = state; who = voice;
		}
		var sound = new List<float>(); var r = new Random(seed);
		foreach (string part in Parts(text))
		{
			// Very short calls sometimes get lost and turn into a long moan. Then the end comes late or never: speak it again.
			bool complete = false;
			for (int go = 0; go < 4 && !closing; go++)
			{
				int from = sound.Count;
				// A neutral cadence helps short exclamations finish cleanly.
				string line = go >= 2 && part.Length <= 36 ? part.TrimEnd('!', '?', '.') + (part.EndsWith(".") ? "!" : ".") : part;
				if (Say(line, r, sound) && sound.Count > from) { complete = true; break; }
				sound.RemoveRange(from, sound.Count - from);
			}
			if (closing || !complete) return null;
		}
		return sound.Count == 0 ? null : sound.ToArray();
	}

	/// <summary>Speaks one part. False: the model found no end, so the sound is no good.</summary>
	bool Say(string text, Random r, List<float> sound)
	{
		// The dots are a breath. Without them the first sound of the sentence is missing.
		var ids = Spell("... " + text); float[] meaning;
		using (var o = new RunOptions()) using (var v = OrtValue.CreateTensorValueFromMemory(ids, new long[] { 1, ids.Length })) using (var m = words.Run(o, new[] { "token_ids" }, new[] { v }, words.OutputNames)) meaning = m[0].GetTensorDataAsSpan<float>().ToArray();
		var state = person;
		using (var none = Of(new float[0], 1, 0, SLIM)) using (var said = Of(meaning, 1, ids.Length, WIDE)) Step(thought, ref state, true, ("sequence", none), ("text_embeddings", said));
		var x = new float[SLIM]; for (int i = 0; i < SLIM; i++) x[i] = float.NaN;
		var all = new List<float>();
		int most = (int)Math.Ceiling((ids.Length / 3.0 + 2) * 12.5), end = int.MaxValue, rest = text.Split(' ').Length <= 4 ? 5 : 3;
		for (int k = 0; k < most && !closing; k++)
		{
			float[][] t;
			using (var now = Of(x, 1, 1, SLIM)) using (var none = Of(new float[0], 1, 0, WIDE)) t = Step(thought, ref state, false, ("sequence", now), ("text_embeddings", none));
			if (t[1][0] > -4 && end == int.MaxValue) end = k + rest;
			if (k >= end) break;
			x = new float[SLIM];
			for (int i = 0; i < SLIM; i++) x[i] = (float)(Math.Sqrt(-2 * Math.Log(1 - r.NextDouble()) * HEAT) * Math.Cos(2 * Math.PI * r.NextDouble()));
			using (var o = new RunOptions()) using (var c = Of(t[0], 1, WIDE)) using (var a = Of(new float[] { 0 }, 1, 1)) using (var b = Of(new float[] { 1 }, 1, 1)) using (var n = Of(x, 1, SLIM))
			using (var d = flow.Run(o, new[] { "c", "s", "t", "x" }, new[] { c, a, b, n }, flow.OutputNames)) { var way = d[0].GetTensorDataAsSpan<float>(); var y = new float[SLIM]; for (int i = 0; i < SLIM; i++) y[i] = x[i] + way[i]; x = y; }
			all.AddRange(x);
		}
		Free(state);
		// Usual are 0.3 s plus 0.1 s for every letter of a short call. Three times that is moaning.
		if (end == int.MaxValue && text.Length < 60 || all.Count / SLIM > 12.5 * (.8 + .15 * text.Length)) return false;
		state = Blank(throat, 0);
		var said2 = all.ToArray();
		for (int at = 0; at < said2.Length && !closing; at += 12 * SLIM)
		{
			var some = new float[Math.Min(12 * SLIM, said2.Length - at)]; Array.Copy(said2, at, some, 0, some.Length);
			using (var now = Of(some, 1, some.Length / SLIM, SLIM)) sound.AddRange(Step(throat, ref state, false, ("latent", now))[0]);
		}
		Free(state);
		return true;
	}
}
}
