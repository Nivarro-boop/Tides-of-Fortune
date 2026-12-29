#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Befehle rufen: Taste halten, sprechen, loslassen. An Bord hört die Crew, an Land die Person vor dir.</summary>
public sealed class VoiceCrew : Node
{
	public const string HINT="Befehle an Bord: Segel setzen, mehr Segel, Segel einholen, Anker werfen, Anker lichten, Leinen los, festmachen, Wende, Halse, beidrehen, Kurs Nord, Kurs Südwest, Backbord, Steuerbord, Kurs halten, Feuer Backbord, Breitseite, reparieren, Lagebericht, Feind in Sicht, zum Ziel.";
	public Var app;
	public bool down;
	bool asked;
	public string heard="",answer="",who="";
	public double until;
	double clock,goal_until,talk_until;
	string pending="";
	int speaker=-1,turn;

	public VoiceCrew(){hooks|=Hook.process;}
	public static VoiceCrew New()=>new VoiceCrew();
	Var voice=>app.parley.voice;

	public Var setup(Var owner)
	{
		app=owner;
		name="CrewEars";
		voice.heard_.connect(Lam(_q=>{Heard(Arg(_q,0).Str);return default;}));
		return default;
	}

	public bool Listening=>down;
	public bool Thinking=>asked&&!down;
	public bool Visible=>down||asked||clock<until;

	/// <summary>Taste gedrückt oder losgelassen. Das Mikrofon ist nur dazwischen offen.</summary>
	public void Press(bool on)
	{
		if(on){
			if(down||asked||T(app.parley.open()))return;
			if(!T(app.options.mic)){
				app.tell("info","Mikrofon ist aus · Esc › Einstellungen › Gespräche");
				return;
			}
			heard=answer="";
			voice.hush();
			var ears=voice;
			Var view=app.net.view_;
			ears.hint=In(view.me_.deck,view.ships)?HINT:"Gespräch auf der Insel.";
			voice.listen(true);
			if(!T(voice.active_)){
				app.tell("info",voice.problem);
				return;
			}
			voice.hold(true);
			down=asked=true;
			return;
		}
		if(!down)return;
		down=false;
		voice.hold(false);
		AudioServer.set_input_device_active(false);
		if(voice.state_!=VoiceVoice.RECOGNIZING)Fail("Zu kurz. Taste halten, sprechen, loslassen.");
	}

	/// <summary>Ein Gespräch beginnt: Der angefangene Zuruf entfällt, sonst nähme seine späte Antwort dem Gespräch das Mikrofon.</summary>
	public void Drop()
	{
		if(!asked&&!down)return;
		asked=down=false;
		until=0;
		voice.listen(false);
	}

	/// <summary>Für Tests: ein Satz aus einer Datei statt aus dem Mikrofon.</summary>
	public void Expect(string file)
	{
		heard=answer="";
		asked=true;
		var ears=voice;
		ears.hint=HINT;
		voice.recognize(file);
	}

	void Fail(string text)
	{
		asked=down=false;
		voice.listen(false);
		who="";
		answer=text;
		until=clock+4;
	}

	void Heard(string text)
	{
		if(!asked)return;
		if(text.Trim()==""){Fail("Nichts verstanden. Sprich noch einmal.");return;}
		asked=down=false;
		voice.listen(false);
		Tell(text);
	}

	/// <summary>Ein erkannter Satz.</summary>
	public void Tell(string text)
	{
		var net=app.net;
		heard=text;
		who=answer="";
		until=clock+6;
		var v=net.view_;
		var me=v.me_;
		if(v.respawn>0||T(net.training))return;
		if(!In(me.deck,v.ships)){
			if(!T(v.focus.is_empty())&&v.focus[0]=="talk"){
				pending=text;
				talk_until=clock+2.5;
				net.@do("interact");
			}
			else{
				answer="Hier hört dich gerade niemand.";
			}
			return;
		}
		Var order=SimOrders.understand(text);
		int what=(int)toint(order[0]).I;
		if(what==0){
			Say(order[1]==1?"Verstanden, wir lassen es.":Chat(text),1);
			return;
		}
		if(what<=SimOrders.STEADY){
			var pilot=app.pilot;
			pilot.active_=false;
		}
		if(what==SimOrders.HELM){
			if(T(me.helm_))Say("Du stehst doch schon am Ruder.",0);
			else{
				net.@do("helm");
				Say("Dein Ruder, Kapitän!",0);
			}
		}
		else if(what==SimOrders.GOAL){
			if(T(app.pilot.active_))Say("Wir sind schon unterwegs.",0);
			else if(T(UiNavigation.active(app).is_empty()))Say("Welches Ziel? Setz eins auf der Karte.",0);
			else{
				if(!T(me.helm_))net.@do("helm");
				goal_until=clock+2.5;
			}
		}
		else net.@do("shout",what,order[1]);
	}

	static readonly Var CHAT=D("hello","Ahoi, Kapitän!","howare","Alles klar an Bord, Kapitän!","thanks","Immer gern, Kapitän!","love","Du bist auch in Ordnung, Kapitän.","insult","Na, na! So redet man nicht mit seiner Crew.","bye","Wir halten die Stellung.",
		"who","Deine Crew, Kapitän! Wer sonst?","yes","Aye!","no","Dann eben nicht.","food","Ein Eintopf wäre jetzt was Feines.","ai","Ich bin eine Figur in deinem Abenteuer. Aber Befehle verstehe ich!");
	string Chat(string text)
	{
		Var sense=VoiceWits.sense(text)[0];
		turn++;
		if(sense=="joke")return VoiceWits.JOKES[turn%(int)VoiceWits.JOKES.size().I].Str;
		if(sense=="song")return VoiceWits.SONGS[turn%(int)VoiceWits.SONGS.size().I].Str;
		if(sense=="time")return "Es ist "+SimBook.hm(app.net.view_.clock).Str+" Uhr.";
		if(sense=="weather")return SimBook.WEATHERS[clampi(app.net.view_.weather,0,4)].Str+", Kapitän.";
		if(T(CHAT.has(sense)))return CHAT[sense].Str;
		return "Das habe ich nicht verstanden. Sag zum Beispiel: Segel setzen.";
	}

	/// <summary>Wer auf dem eigenen Schiff für diese Aufgabe spricht. Ohne angeheuerte Crew antwortet der Schiffsjunge.</summary>
	Var Person(int role)
	{
		var net=app.net;
		speaker=-1;
		var hands=net.view_.me_.deck==net.who?net.d.hands:A();
		if(!In(role,hands)&&!T(hands.is_empty()))role=(int)toint(hands[0]).I;
		if(!In(role,hands))return D("i",-1,"name","Jonte","title","Schiffsjunge","female",false,"job",SimFolk.SAILOR,"cast",0);
		speaker=(int)hands.find(role).I;
		string mate=T(net.d.has("mates"))?net.d.mates.get(role,"").Str:"";
		if(mate=="")mate=SimBook.HANDS[role].Str;
		return D("i",-1,"name",mate.Split("  ")[0],"title",SimBook.HANDS[role],"female",role==0||role==2,"job",A(SimFolk.SAILOR,SimFolk.CARPENTER,SimFolk.GUARD,SimFolk.ELDER)[role]);
	}

	public void Say(string text,int role)
	{
		Var person=Person(role);
		who=person.name_.Str;
		answer=text;
		until=clock+4+text.Length*0.05;
		if(T(app.parley.open()))return;
		voice.hush();
		voice.say(person,text);
	}

	/// <summary>Antwort aus der Welt: „Rolle|Satz“.</summary>
	public void Reply(string msg)
	{
		int cut=msg.IndexOf('|');
		if(cut<1)return;
		Say(msg.Substring(cut+1),(int)toint(msg.Substring(0,cut)).I);
	}

	public override Var _process(Var dt)
	{
		clock+=dt.R;
		if(!T(app.playing)||!T(app.net)||!T(app.net.linked)||T(app.net.view_.is_empty())){
			if(asked||down)Fail("");
			pending="";
			until=0;
			return default;
		}
		if(down&&(!T(app.focused)||T(app.front_.is_open())))Press(false);
		// Lange Sätze beendet das Mikrofon selbst.
		if(down&&voice.state_==VoiceVoice.RECOGNIZING){
			down=false;
			AudioServer.set_input_device_active(false);
		}
		if(asked&&!down&&voice.state_!=VoiceVoice.RECOGNIZING)Fail(voice.problem!=""?voice.problem.Str:"Nichts verstanden. Sprich noch einmal.");
		if(pending!=""){
			if(T(app.parley.open())){
				string text=pending;
				pending="";
				until=0;
				app.parley.tell(text);
			}
			else if(clock>talk_until)pending="";
		}
		if(goal_until>0){
			if(T(app.net.view_.me_.helm_)){
				goal_until=0;
				if(!T(app.pilot.active_))app._navigator();
				if(T(app.pilot.active_))Say("Kurs auf "+app.pilot.name_.Str+"!",0);
			}
			else if(clock>goal_until){
				goal_until=0;
				Say("Am Ruder steht schon jemand.",0);
			}
		}
		if(!T(app.parley.open())&&T(voice.speaking())&&who!="")voice.place(app.stage.actors.crew_mouth(app.net.view_.me_.deck,speaker));
		return default;
	}
}
}
