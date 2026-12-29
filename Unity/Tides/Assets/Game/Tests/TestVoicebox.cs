#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Lets all twelve people and Corvin speak and stores the sound, so that a speech recogniser can check it (tools/voice/listen.py).</summary>
public sealed class TestVoicebox : SceneTree
{
	public static TestVoicebox New() => new TestVoicebox();
	public override Var _initialize() { fn("run").call_deferred(); return default; }
	public Var run() => Co.Run(Go());
	public static readonly string[] LINES = {
		"Willkommen an Bord, Kapitän! Der Wind steht gut, und hinter dem Riff liegt ein Schatz.",
		"Ich habe hundert Schiffe in den Hafen gebracht. Und nur eins auf die Kaimauer.",
		"Pulver, Kugel, Ruhe. Die Ruhe vergessen die meisten.",
		"Für 80 Goldstücke bekommst du drei Kisten Tee und meinen Segen.",
		"Meine Linsen drehen sich in jedem zweiten Leuchtturm dieser See.",
		"Frischer Fisch! Heute Morgen noch geschwommen!",
		"Halt! Hier kommt keiner ohne Erlaubnis durch, auch du nicht.",
		"Der Krake schläft tief unter uns. Noch schläft er.",
		"Mein Großvater hat diesen Leuchtturm mit bloßen Händen gebaut.",
		"Ich kaufe Zucker, Seide und Geheimnisse. Geheimnisse zahle ich am besten.",
		"Setz dich ans Feuer und erzähl mir von deiner Reise, sie war bestimmt gefährlich.",
		"Wer den Sternenkompass sucht, der findet zuerst seinen eigenen Schatten.",
		"Kannst du mir zeigen, wie man ein Segel setzt? Bitte!" };
	async System.Threading.Tasks.Task<Var> Go()
	{
		if (Mouth.Now == null) { print("FAIL no voice"); quit(1); return default; }
		foreach (string job in new[] { "Corvin", "Olaf", "Nela", "Ida", "Hanno" })
		{
			Var who = D("name", job, "title", "Probe", "female", job == "Nela" || job == "Ida", "job", SimFolk.SAILOR), v = VoiceVoice.brain_voice(who);
			if (v[0].I < 0 || v[0].I > 12 || (job == "Corvin") != (v[0].I == 12) || v[0] != VoiceVoice.brain_voice(who)[0]) { print("FAIL cast ", job, " ", v); quit(1); return default; }
		}
		// One line for every voice, in the order of the cast.
		var people = new int[LINES.Length];
		for (int i = 0; i < people.Length; i++) people[i] = i;
		var ids = new int[people.Length];
		long t0 = Time.get_ticks_msec().I;
		for (int i = 0; i < ids.Length; i++)
		{
			ids[i] = Mouth.Now.Say(LINES[i], people[i], 1, true);
		}
		for (int i = 0; i < ids.Length; i++)
		{
			Var s;
			while (!Mouth.Now.Take(ids[i], out s)) { if (Time.get_ticks_msec().I - t0 > 60000) { print("FAIL too slow"); quit(1); return default; } await Co.Wait(process_frame); }
			if (!T(s)) { print("FAIL silent ", i); continue; }
			((AudioStreamWAV)s.O_).save_to_wav("res://.work/voice_" + i + ".wav");
			print("SAID ", i, " after ", Time.get_ticks_msec().I - t0, " ms, ", s.get_length(), " s");
		}
		print("VOICEBOX PASS");
		quit();
		return default;
	}
}
}
