#pragma warning disable
using System;
using System.Collections.Generic;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Pictures of the people: every motion in eight moments, faces and clothes from near. --only=a,b chooses pages.</summary>
public sealed class TestGestures : SceneTree
{
	public static TestGestures New() => new TestGestures();
	Var studio, stage, cam;
	sealed class Row { public string name; public int state; public float speed = -1, act, step = .12f, warm = 1.2f, climb; public bool armed; public int swing; public Action<ArtSailor> set; public float face = .75f; }
	public override Var _initialize() { fn("run").call_deferred(); return default; }
	public Var run() => Co.Run(Go());

	static readonly Var LOOK = A(1, 1, 0, 0, 0, 1, 2, 2);
	static Row R(string n, int state, float speed = -1, float act = 0, bool armed = false, int swing = 0, float step = .12f, float warm = 1.2f, Action<ArtSailor> set = null, float climb = 0, float face = .75f) => new Row { name = n, state = state, speed = speed, act = act, armed = armed, swing = swing, step = step, warm = warm, set = set, climb = climb, face = face };

	async System.Threading.Tasks.Task<Var> Go()
	{
		studio = (Var)ArtStudio.New();
		stage = (Var)new Node3D();
		root.add_child(stage);
		cam = (Var)new Camera3D();
		stage.add_child(cam);
		cam.current = true;
		Var e = (Var)new TidesRuntime.Environment();
		e.background_mode = TidesRuntime.Environment.BG_COLOR; e.background_color = Col("6f7f8c");
		e.ambient_light_source = TidesRuntime.Environment.AMBIENT_SOURCE_COLOR; e.ambient_light_color = Col("cfdfec"); e.ambient_light_energy = 0.72;
		e.reflected_light_source = TidesRuntime.Environment.REFLECTION_SOURCE_DISABLED;
		e.tonemap_mode = TidesRuntime.Environment.TONE_MAPPER_AGX; e.tonemap_exposure = 1.08;
		cam.environment_ = e;
		for (int i = 0; i < 2; i++)
		{
			Var key = (Var)new DirectionalLight3D();
			stage.add_child(key);
			key.light_energy = i == 0 ? 2.35 : 1.0; key.light_color = i == 0 ? Col("ffe6bd") : Col("9fd4e6");
			key.rotation_degrees = Vec3(i == 0 ? -40 : -13, i == 0 ? -30 : 143, 0);
			key.shadow_enabled = i == 0;
		}
		var pages = new Dictionary<string, Row[]> {
			["walk"] = new[] { R("walk", 1, 1.6f, step: .15f), R("jog", 1, 5f, step: .1f), R("run", 2, 8.7f, step: .08f) },
			["blows"] = new[] { R("a", 0, act: .29f, armed: true, swing: 0, step: .11f), R("b", 0, act: .29f, armed: true, swing: 1, step: .11f), R("c", 0, act: .29f, armed: true, swing: 2, step: .11f) },
			["fight"] = new[] { R("runblow", 2, 8.7f, .29f, true, 1, .08f), R("guard", 7, armed: true, step: .2f), R("dash", 8, step: .05f, warm: 0) },
			["gun"] = new[] { R("gun", 0, act: .29f, armed: true, step: .08f, set: s => s.handgun = true), R("gunrun", 1, 5f, armed: true, step: .1f, set: s => s.handgun = true), R("idle", 0, step: .9f) },
			["air"] = new[] { R("up", 3, climb: 4, step: .1f), R("down", 3, climb: -5, step: .1f), R("yield", 10, step: .4f) },
			["water"] = new[] { R("tread", 5, 0, step: .25f), R("swim", 5, 3, step: .2f), R("dive", 6, 3, step: .2f, climb: -1) },
			["work"] = new[] { R("helm", 4, step: .3f), R("wave", 9, step: .1f), R("chop", 11, step: .25f) },
			["rest"] = new[] { R("sit", 12, step: 1.1f), R("fish", 13, step: .5f), R("tend", 14, step: .5f) },
			["folk"] = new[] { R("talk", 15, step: .5f), R("cheer", 16, step: .15f), R("strum", 17, step: .1f) },
			["inn"] = new[] { R("wipe", 18, step: .2f), R("serve", 1, 1.6f, step: .15f, set: s => s.serving = true), R("carry", 1, 1.6f, step: .15f, set: s => s.carrying = true) },
			["mug"] = new[] { R("mugsit", 12, step: .1f, set: s => { s.holding = "mug"; s.sip = 1; }), R("mug", 0, step: .1f, set: s => s.holding = "mug"), R("hail", 0, step: .1f, set: s => s.hail = 1) },
		};
		Var want = NetServer.arguments().get("only", "");
		foreach (var p in pages)
		{
			if (want.Str != "" && Array.IndexOf(want.Str.Split(','), p.Key) < 0) continue;
			var all = new List<Var>();
			for (int r = 0; r < p.Value.Length; r++) for (int k = 0; k < 8; k++)
			{
				var o = p.Value[r];
				var s = ArtSailor.New(); Var v = (Var)s;
				stage.add_child(v); all.Add(v);
				s.setup(studio, k < 4 ? LOOK : A(3, 3, 4, 3, 1, 2, 0, 2, 1), A(-1, -1, -1), 0);
				o.set?.Invoke(s);
				if (o.speed >= 0) s.pace = o.speed;
				float t = 0, end = o.warm + k * o.step, act = 0; bool hit = false;
				while (t < end)
				{
					t += .016f;
					if (!hit && o.act > 0 && t >= o.warm) { hit = true; act = o.act; } else act = Math.Max(0, act - .016f);
					v.position_ = Vec3(0, o.climb * t, -Math.Max(0, o.speed) * t);
					s.pose(.016, o.state, act, o.swing, o.armed, false, Vec2(Math.Max(0, o.speed), o.climb));
				}
				v.position_ = Vec3((k - 3.5) * 1.55, (1 - r) * 2.45, 0);
				v.rotation = Vec3(0, PI + o.face, 0);
			}
			cam.fov = 12.0;
			cam.look_at_from_position(Vec3(0, 3.2, 36), Vec3(0, .95, 0), Vector3.UP);
			await Shot(p.Key);
			foreach (var x in all) { Var v = x; v.visible = false; v.queue_free(); }
		}
		// Clothes from near: full figure and face.
		var looks = new[] { LOOK, A(3, 3, 4, 3, 1, 2, 0, 2, 1), A(0, 0, 1, 1, 3, 4, 1, 0), A(2, 4, 5, 2, 5, 1, 0, 1, 1), A(4, 2, 3, 3, 2, 6, 1, 1), A(1, 4, 6, 2, 6, 1, 1, 0), A(0, 3, 2, 1, 4, 5, 2, 2), A(2, 2, 2, 0, 7, 3, 0, 1, 1) };
		for (int page = 0; page < 4; page++)
		{
			string n = new[] { "clothes", "back", "faces", "faces2" }[page];
			if (want.Str != "" && Array.IndexOf(want.Str.Split(','), n) < 0) continue;
			var all = new List<Var>();
			for (int k = 0; k < 8; k++)
			{
				var s = ArtSailor.New(); Var v = (Var)s;
				stage.add_child(v); all.Add(v);
				s.setup(studio, looks[k], A(k == 0 ? 10 : -1, k == 4 ? 11 : -1, k == 1 ? 14 : -1), 0);
				for (int i = 0; i < 40; i++) s.pose(.016, 0, 0, 0, page == 1, page == 1);
				float w = page >= 2 ? .50f : 1.2f;
				v.position_ = Vec3((k % 4 - 1.5) * w, page >= 2 ? (k / 4 == page - 2 ? 0 : 50) : (k < 4 ? 1.1 : -1.1), 0);
				v.rotation = Vec3(0, (page == 1 ? .4 : PI + .35), 0);
			}
			double look = page >= 2 ? 1.72 : .98;
			cam.fov = page >= 2 ? 6.0 : 12.0;
			cam.look_at_from_position(Vec3(0, look + .6, page >= 2 ? 11 : 21), Vec3(0, look, 0), Vector3.UP);
			await Shot(n);
			foreach (var x in all) { Var v = x; v.visible = false; v.queue_free(); }
		}
		quit();
		return default;
	}

	async System.Threading.Tasks.Task<Var> Shot(string n)
	{
		for (int i = 0; i < 4; i++) await Co.Wait(process_frame);
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/gesture_" + n + ".png");
		print("SHOT ", n);
		return default;
	}
}
}
