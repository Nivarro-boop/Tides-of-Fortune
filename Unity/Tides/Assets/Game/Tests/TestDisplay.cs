#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Prüft Fenster, randloses Fenster und Vollbild.</summary>
public sealed class TestDisplay : SceneTree
{
	public Var app;
	public Var errors=A();

	public TestDisplay()
	{
	}
	public static TestDisplay New()=>new TestDisplay();

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var wait(Var seconds)=>Co.Run(wait_co(seconds));
	async System.Threading.Tasks.Task<Var> wait_co(Var seconds)
	{
		seconds=tofloat(seconds);
		await Co.Wait(create_timer(seconds).timeout_);
		await Co.Wait(process_frame);
		return default;
	}

	public Var check(Var ok,Var what)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("OK   ")):((Var)("FAIL ")))+what+"  mode=",DisplayServer.window_get_mode()," size=",DisplayServer.window_get_size()," borderless=",DisplayServer.window_get_flag(DisplayServer.WINDOW_FLAG_BORDERLESS));
		if(!T(ok))errors.append(what);
		return default;
	}

	public Var pick(Var mode)=>Co.Run(pick_co(mode));
	async System.Threading.Tasks.Task<Var> pick_co(Var mode)
	{
		mode=toint(mode);
		app.set_display(mode);
		{Var t1_=app.options;t1_.display_=mode;}
		app.apply_option("display");
		await Co.Wait(wait(0.7));
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		app=(Var)GameClient.New();
		app.qa="qa-display-"+str(OS.get_process_id())+"-";
		root.add_child(app);
		await Co.Wait(wait(0.4));
		app.manage_window=true;
		Var screen=app.screen_index();
		Var full=DisplayServer.screen_get_size(screen);
		Var sizes=app.window_sizes();
		check(sizes.size()>0&&T(sizes.all(Lam(_q3=>{Var s=Arg(_q3,0);return (Var)(s.x<=full.x&&s.y<=full.y);}))),"Fenstergrößen passen auf den Bildschirm");
		{Var t2_=app.options;t2_.window_=app.size_text(sizes[0]);}
		await Co.Wait(pick(0));
		check(DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_WINDOWED&&DisplayServer.window_get_size()==sizes[0]&&!T(DisplayServer.window_get_flag(DisplayServer.WINDOW_FLAG_BORDERLESS)),"Fenster");
		Var area=DisplayServer.screen_get_usable_rect(screen);
		check(area.has_point(DisplayServer.window_get_position()),"Fenster liegt auf dem Bildschirm");
		await Co.Wait(pick(1));
		check(DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_FULLSCREEN,"Randloses Fenster");
		await Co.Wait(pick(2));
		check(DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_EXCLUSIVE_FULLSCREEN,"Vollbild");
		await Co.Wait(pick(1));
		check(DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_FULLSCREEN,"Vollbild zu randlos");
		app.toggle_fullscreen();
		await Co.Wait(wait(0.7));
		check(app.options.display_==0&&DisplayServer.window_get_mode()==DisplayServer.WINDOW_MODE_WINDOWED&&!T(DisplayServer.window_get_flag(DisplayServer.WINDOW_FLAG_BORDERLESS)),"F11 zurück ins Fenster");
		app.toggle_fullscreen();
		await Co.Wait(wait(0.7));
		check(app.options.display_==1,"F11 merkt sich den Vollbildmodus");
		await Co.Wait(pick(0));
		{Var t3_=app.options;t3_.render_=67;}
		app.apply_option("render");
		check(is_equal_approx(root.scaling_3d_scale,0.67),"Renderauflösung");
		check(app.parse_size("1600x900")==Vec2i(1600,900)&&app.parse_size("abc")==Vector2i.ZERO&&app.parse_size("20x20")==Vector2i.ZERO,"Größen lesen");
		app.quitting=true;
		app.sound_.finish();
		await Co.Wait(wait(0.2));
		print("DISPLAY ",(T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL"))," errors=",errors);
		quit((T(errors.is_empty())?((Var)0):((Var)1)));
		return default;
	}
}
}
