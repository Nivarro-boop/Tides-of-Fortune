#pragma warning disable
using System.Threading.Tasks;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Spoken orders with the real recogniser: the game voices say an order, the recogniser hears the file and the crew obeys. The microphone stays closed (window test).</summary>
public sealed class TestCalls : SceneTree
{
	Var app;
	int fails;
	public static TestCalls New()=>new TestCalls();
	public override Var _initialize(){fn("run").call_deferred();return default;}
	public Var run()=>Co.Run(Go());
	async Task step(int n){for(int i=0;i<n;i++)await Co.Wait(process_frame);}
	void check(bool ok,string what,string info=""){print((ok?"OK   ":"FAIL ")+what+"  "+info);if(!ok)fails++;}
	async Task shot(string label)
	{
		app.toast.clear();
		await step(2);
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/call_"+label+".png");
	}
	async Task Start()
	{
		app=(Var)GameClient.New();
		app.qa="qa-call-"+str(Time.get_ticks_usec()).Str+"-";
		root.add_child(app);
		while(!T(app.stage.loaded))await Co.Wait(process_frame);
		app.start_solo(0,1877);
		while(!T(app.playing))await Co.Wait(process_frame);
		var sea=app.net.sea;
		sea.next_weather=99999.0;sea.next_event=99999.0;sea.clock=640.0;sea.weather=0;
		sea.finish_build(1);
		((GameClient)app.O_).tale.clear();
	}
	static readonly (string said,int what)[] LINES={("Segel setzen!",SimOrders.MORE),("Kurs Nordost!",SimOrders.COURSE),("Alle Segel setzen!",SimOrders.FULL),("Feuer Backbord!",SimOrders.FIRE_PORT),("Leinen los!",SimOrders.CAST),("Segel einholen!",SimOrders.STRIKE),("Anker werfen!",SimOrders.DROP),("Lagebericht!",SimOrders.REPORT)};
	static AudioStreamWAV Slower(AudioStreamWAV from)
	{
		var a=((ListB)from.data.O_).a;
		int have=(int)from.data.size().I/2,want=have*2/3;
		var b=new byte[want*2];
		short At(int i)=>System.BitConverter.ToInt16(a,System.Math.Min(i,have-1)*2);
		for(int i=0;i<want;i++){
			int k=i*3/2;
			short v=(short)(i%2==0?(At(k)*2+At(System.Math.Max(0,k-1))+At(k+1))/4:(At(k)+At(k+1))/2);
			b[i*2]=(byte)v;
			b[i*2+1]=(byte)(v>>8);
		}
		return new AudioStreamWAV{format=AudioStreamWAV.FORMAT_16_BITS,mix_rate=16000,data=new ListB(b)};
	}

	async Task<Var> Go()
	{
		await Start();
		var client=(GameClient)app.O_;var ears=client.crew_ears;var voice=app.parley.voice;
		var sea=app.net.sea;var u=sea.players[1];
		var ship=sea.fleet[1];
		// Open water next to the start island, crew aboard.
		ship.p=Vec2(60.0,170.0);ship.yaw=1.2;ship.anchor=false;ship.line_=false;
		u.p=ship.p;u.deck=1;u.y=SimBook.DECK;u.local_=Vec2(0,1.0);
		{var d=u.d;d.hands=A(0,1,2);d.mates=D(0,"Liv  ·  Lotsin",1,"Jaro  ·  Bootsmann",2,"Nela  ·  Kanonierin");}
		{var o=app.options;o.voices=true;}
		sea.mark(u);
		voice.warm(true);
		double end=Time.get_ticks_msec().R+60000;
		while(Time.get_ticks_msec().R<end&&(!T(voice.can_hear())||Mouth.Now==null||!Mouth.Now.Ready))await step(5);
		check(T(voice.can_hear()),"Spracherkennung bereit","whisper "+voice.whisper.Str+", Windows "+voice.windows_ears.Str);
		int right=0;
		for(int i=0;i<LINES.Length;i++){
			var (said,what)=LINES[i];
			int job=Mouth.Now.Say(said,new[]{5,2,4,1}[i%4],1,true);
			Var stream=default;
			end=Time.get_ticks_msec().R+20000;
			while(!Mouth.Now.Take(job,out stream)&&Time.get_ticks_msec().R<end)await step(1);
			if(!T(stream)){check(false,"Stimme für: "+said);continue;}
			string file=ProjectSettings.globalize_path(voice.folder.Str+"probe"+i+".wav").Str;
			// The recogniser wants 16 kHz, the voices speak with 24 kHz.
			var wav=Slower((AudioStreamWAV)stream.O_);
			wav.save_to_wav(file);
			wav.save_to_wav(ProjectSettings.globalize_path("res://.work/call_"+i+".wav").Str);
			double t0=Time.get_ticks_msec().R;
			ears.Expect(file);
			if(i==0){await step(2);await shot("thinking");}
			while(ears.Thinking&&Time.get_ticks_msec().R<t0+30000)await step(1);
			double took=Time.get_ticks_msec().R-t0;
			end=Time.get_ticks_msec().R+4000;
			while(ears.answer==""&&Time.get_ticks_msec().R<end)await step(1);
			Var got=SimOrders.understand(ears.heard);
			bool ok=got[0]==what;
			if(ok)right++;
			print((ok?"      ":"  ??? ")+"„"+said+"“ gehört als „"+ears.heard+"“ in "+took.ToString("0")+" ms, "+ears.who+": "+ears.answer);
			if(i==1)await shot("answer");
			end=Time.get_ticks_msec().R+2500;
			while(T(voice.speaking())&&Time.get_ticks_msec().R<end)await step(2);
			await step(35);
		}
		print("      Erkennung: whisper „"+voice.whisper.Str+"“, Windows "+voice.windows_ears.Str);
		check(right>=LINES.Length-1,"Befehle richtig verstanden",right+" von "+LINES.Length);
		check(ship.sail_==0,"Crew hat gehorcht","Segel "+ship.sail_.Str);
		{var o=app.options;o.mic=false;}
		ears.Press(true);
		check(!ears.down&&!T(voice.active_),"Ausgeschaltetes Mikrofon bleibt zu");
		print("CALLS "+(fails==0?"PASS":"FAIL")+" "+fails);
		quit(fails);
		return default;
	}
}
}
