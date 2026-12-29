#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Führt ein Gespräch: Satz verstehen, Tat ausführen, Antwort bilden und sprechen lassen.</summary>
public sealed class VoiceParley : Node
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var MEMORY="user://talks.json";
	public static readonly Var FILLER=A("Hm, lass mich überlegen …","Tja, wie sag ich das …","Moment …");
	public Var changed=new Signal("changed");
	public Var app;
	public Var voice;
	public Var mind;
	public Var id=-1;
	public Var i=-1;
	public Var person=D();
	public Var you="";
	public Var said="";
	public Var thinking=false;
	public Var since=0.0;
	public Var filler=false;
	public Var leaving=false;
	public Var turns=D();
	public Var last="";
	public Var fallback="";
	public Var reply=A();
	public Var memory=D();
	public Var fresh=true;
	public Var revision=0;
	public Var quiet_note="";
	public Var early="";

	public VoiceParley()
	{
		hooks|=Hook.process;
		voice=(Var)VoiceVoice.New();
		mind=(Var)VoiceMind.New();
	}
	public static VoiceParley New()=>new VoiceParley();

	public Var setup(Var owner)
	{
		app=owner;
		name="Parley";
		voice.options=app.options;
		mind.options=app.options;
		add_child(voice);
		add_child(mind);
		voice.heard_.connect(fn("_heard"));
		voice.changed.connect(fn("_touch"));
		mind.changed.connect(fn("_touch"));
		mind.sentence.connect(fn("_speak"));
		mind.finished.connect(fn("_thought"));
		if(app.qa==""&&T(FileAccess.file_exists(MEMORY))){
			Var data=JSON.parse_string(FileAccess.get_file_as_string(MEMORY));
			if(type_of(data)==K.TYPE_DICTIONARY)memory=data;
		}
		return default;
	}

	public Var _touch()
	{
		revision+=1;
		changed.emit();
		return default;
	}

	public Var open()
	{
		return tobool(id>=0);
	}

	public Var isle()
	{
		return app.net.world.islands[id];
	}

	public Var _key()
	{
		return ((Var)("%d:%d:%d"))%A(app.net.world.world_seed,id,i);
	}

	public Var begin(Var where,Var who)
	{
		where=toint(where);who=toint(who);
		if(!T(app.net)||!T(app.net.linked)||where<0||where>=app.net.world.islands.size())return tobool(false);
		app.net.world.ensure(where);
		Var found=SimGossip.partner(app.net.world.islands[where],who,app.net.d);
		if(T(found.is_empty()))return tobool(false);
		if(T(open())&&where==id&&who==i)return tobool(true);
		end();
		if(app.O_ is GameClient game&&game.crew_ears!=null)game.crew_ears.Drop();
		id=where;
		i=who;
		person=found;
		you="";
		said="";
		quiet_note="";
		turns=D();
		last="";
		leaving=false;
		early="";
		voice.hint=((Var)("Gespräch auf %s mit %s. %s"))%A(isle().name_,person.name_,((Var)(", ")).join(((isle().folk).map(Lam(_q3=>{Var p=Arg(_q3,0);return tobool(p.name_);}))).slice(0,10)));
		voice.hush();
		voice.warm(app.options.mic);
		mind.check();
		mind.warm();
		Var hello=(i>=SimFolk.NEIGHBOR&&i<SimFolk.VENDOR?SimGossip.errand_line(id,i-SimFolk.NEIGHBOR,SimBook.errand(app.net.d,id)):SimGossip.greeting(isle(),person,_context()));
		_speak(hello);
		if(T(app.options.mic))voice.listen(true);
		_touch();
		return tobool(true);
	}

	public Var end()
	{
		if(!T(open()))return default;
		mind.cancel();
		voice.listen(false);
		voice.hush();
		thinking=false;
		id=-1;
		i=-1;
		person=D();
		if(app.qa==""){
			while(memory.size()>60)memory.erase(memory.keys()[0]);
			Var file=FileAccess.open(MEMORY,FileAccess.WRITE);
			if(T(file))file.store_string(JSON.stringify(memory));
		}
		_touch();
		return default;
	}

	public Var microphone(Var on)
	{
		on=tobool(on);
		{Var t1_=app.options;t1_.mic=on;}
		app.save_config();
		voice.listen(T(on)&&T(open()));
		_touch();
		return default;
	}

	public Var _context()
	{
		Var v=app.net.view_;
		Var d=app.net.d;
		Var day=SimGossip.today(v.age);
		Var wish=(i<SimFolk.NEIGHBOR?SimGossip.wish(app.net.world,isle(),person,day):D());
		return D("clock",v.clock,"age",v.age,"weather",v.weather,"event",v.@event.get("kind",-1),"d",d,"act",(i<SimFolk.GUEST?_house().act_of(id,i):app.stage.room.act_of(i)),"wish",wish,"done",d.get("favors",D()).get(SimGossip.key(id,i),-1)==day,"have",(T(wish.is_empty())?((Var)0):d.bag[wish.item_]-toint(In(wish.item_,d.gear))),"turn",0,"last",last);
	}

	public Var _heard(Var text)
	{
		if(!T(open()))return default;
		quiet_note=(text!=""?((Var)""):((Var)("Nichts verstanden. Sprich noch einmal.")));
		if(text!="")tell(text);
		_touch();
		return default;
	}

	// Ein Satz des Spielers, gesprochen, getippt oder angeklickt.
	public Var tell(Var text)
	{
		text=text.strip_edges().left(240);
		if(text==""||!T(open())||T(leaving))return default;
		mind.cancel();
		voice.hush();
		you=text;
		said="";
		reply=A();
		quiet_note="";
		Var ctx=_context();
		Var names=((isle().folk).filter(Lam(_q2=>{Var p=Arg(_q2,0);return (Var)(p.i!=person.i);}))).map(Lam(_q4=>{Var p2=Arg(_q4,0);return p2.name_;}));
		Var intent=VoiceWits.sense(text,names)[0];
		ctx.turn=turns.get(intent,0);
		turns[intent]=ctx.turn+1;
		Var answer=VoiceWits.understand(app.net.world,isle(),person,text,ctx);
		last=answer.intent;
		_act(answer.do_);
		leaving=answer.do_=="bye";
		fallback=answer.say_;
		if(T(mind.ready())){
			thinking=true;
			filler=false;
			since=0.0;
			mind.ask(_role(ctx,answer),_history(),text);
		}
		else{
			_speak(answer.say_);
			_remember();
		}
		_touch();
		return default;
	}

	public Var _act(Var what)
	{
		Var a=isle();
		Var world=app.net.world;
		if(T(app.net.training))return default;
		{
			Var t2_=what;
			if(t2_=="port"){
				Var port=world.nearest_port(a.p,a.id);
				app.set_pin(world.dock(port),world.islands[port].name_);
			}
			else if(t2_=="wreck")app.set_pin(a.wreck,"Wrack vor "+a.name_);
			else if(t2_=="chest")app.set_pin(a.cache,"Truhe auf "+a.name_);
			else if(t2_=="secret")app.set_pin(world.marker(a.id),"Kreuz der Schatzkarte");
			else if(t2_=="camp")app.set_pin(a.camp,"Schmugglerlager");
			else if(t2_=="isle"){
				Var other=SimGossip._nearest_isle(world,a);
				app.set_pin(other.p+other.p.direction_to(a.p)*(other.r+14.0),other.name_);
			}
			else if(t2_=="give")app.net.@do("favor",id,i);
		}
		return default;
	}

	public Var _history()
	{
		return memory.get(_key(),A()).slice(-8);
	}

	public Var _remember()
	{
		Var log_=memory.get(_key(),A());
		log_.append(A("user",you));
		log_.append(A("assistant",(!T(reply.is_empty())?((Var)(" ")).join(reply):fallback)));
		memory.erase(_key());
		memory[_key()]=log_.slice(-10);
		return default;
	}

	public Var _speak(Var text)
	{
		reply.append(text);
		voice.say(person,text,fn("_began"));
		return default;
	}

	// Untertitel laufen mit der Stimme.
	// Wer die Figur zeichnet: Insel (WorldVillagers.cs) oder Schankraum (WorldInterior.cs).
	public Var _house()
	{
		return (i>=SimFolk.GUEST?app.stage.room:app.stage.actors.people_);
	}

	public Var _began(Var text,Var span)
	{
		span=tofloat(span);
		thinking=false;
		said=(said==""?text:said+" "+text);
		if(said.length()>230)said=text;
		_house().speak(i,span);
		_touch();
		return default;
	}

	public Var _thought(Var ok)
	{
		ok=tobool(ok);
		if(!T(ok)){
			reply=A();
			_speak(fallback);
		}
		_remember();
		_touch();
		return default;
	}

	public override Var _process(Var dt)
	{
		dt=tofloat(dt);
		if(!T(open()))return default;
		if(!T(app.playing)||!T(app.net)||!T(app.net.linked)||T(app.net.view_.is_empty())||app.net.view_.respawn>0){
			end();
			return default;
		}
		voice.place(app.stage.actors.mouth_of(i));
		if(T(thinking)){
			since+=dt;
			// Auf langsamen PCs überbrückt ein Füllsatz die Denkpause.
			if(since>3.2&&!T(filler)&&!T(voice.speaking())){
				filler=true;
				voice.say(person,FILLER[randi()%FILLER.size()],Lam(_q1=>{Var _text=Arg(_q1,0);Var span=Arg(_q1,1);_house().speak(i,span);return default;}));
			}
		}
		if(T(leaving)&&!T(voice.speaking())&&!T(mind.busy())){
			leaving=false;
			app.front_.close();
		}
		return default;
	}

	public Var state_text()
	{
		if(voice.state_==voice.HEARING)return (Var)("Ich höre dich …");
		if(voice.state_==voice.RECOGNIZING)return (Var)("Moment, ich verstehe gerade …");
		if(T(thinking))return person.name_+" denkt nach …";
		if(T(voice.speaking()))return person.name_+" spricht";
		if(quiet_note!="")return quiet_note;
		if(voice.problem!=""&&T(app.options.mic))return voice.problem;
		if(T(voice.active_)){
			if(!T(voice.can_hear()))return (Var)("Spracherkennung startet …");
			return (T(app.options.handsfree)?((Var)("Sprich einfach los")):((Var)("Leertaste halten und sprechen")));
		}
		return (Var)("Mikrofon ist aus");
	}

	public Var _role(Var ctx,Var answer)
	{
		Var a=isle();
		Var world=app.net.world;
		Var child=person.job==SimFolk.CHILD;
		Var mood=A("herzlich und offen","brummig, aber gutmütig","verträumt","stolz auf die eigene Insel")[person.mood];
		Var lines=A(((Var)("Du bist %s, %s auf der Insel %s in der Bernsteinsee, einer Welt der Segelschiffe und Piraten. Du bist %s."))%A(person.name_,(T(child)?((Var)("ein Kind von %d Jahren"))%(7+person.i%4):person.title_),a.name_,mood),((Var)("Du sprichst mit %s, Kapitän eines Schiffs. Antworte laut gesprochen auf Deutsch, in der Ich-Form, in ein bis drei kurzen Sätzen. Sprich den Spieler mit du an. Keine Listen, keine Sternchen, keine Regieanweisungen, keine Emojis."))%ctx.d.name_,"Geh genau auf das ein, was gesagt wurde. Stell ab und zu eine Gegenfrage. Wiederhole dich nicht.","Erfinde keine Orte, Schätze, Preise oder Belohnungen. Wenn du etwas nicht weißt, gib es zu. Von Technik und der Welt außerhalb der Bernsteinsee weißt du nichts.","Bleib jugendfrei. Bei Beleidigungen oder unpassenden Themen wechselst du freundlich das Thema. Klingt der Spieler ernsthaft verzweifelt, sag ihm ruhig, dass er mit einem vertrauten Menschen reden soll.","Das weißt du:",((Var)("- Es ist %s Uhr, Wetter: %s."))%A(SimBook.hm(ctx.clock),SimBook.WEATHERS[clampi(ctx.weather,0,4)]),((Var)("- Du selbst: %s."))%VoiceWits.DEED.get(ctx.act,"stehst da").replace("sich","dich"),"- Über dich: "+SimGossip.answer(world,a,person,0,1,ctx),"- Über die Insel: "+SimGossip.answer(world,a,person,2,0,ctx));
		Var others=A();
		foreach(Var p in Iter(a.folk)){
			if(p.i==person.i||others.size()>=8)continue;
			Var spot=SimFolk.where(a,p,ctx.clock,ctx.age);
			others.append(((Var)("%s (%s, %s)"))%A(p.name_,p.title_,(T(spot[3])?((Var)"schläft"):VoiceWits.DEED.get(spot[2],"ist hier"))));
		}
		lines.append("- Nachbarn: "+((Var)(", ")).join(others)+".");
		foreach(Var rumor in Iter(SimGossip.rumors(world,a,ctx).slice(0,6)))lines.append("- "+rumor);
		if(!T(ctx.wish_.is_empty())){
			lines.append(((Var)("- Dein Wunsch heute: %s"))%(T(ctx.done)?((Var)("schon erfüllt, du bist dankbar.")):ctx.wish_.text+((Var)(" Belohnung: %d Gold. Der Spieler hat %d von %d dabei."))%A(ctx.wish_.gold,ctx.have,ctx.wish_.n)));
		}
		else if(i<SimFolk.NEIGHBOR)lines.append("- Du brauchst heute keine Hilfe.");
		Var help=toint(ctx.d.get("friends",D()).get(a.id,0));
		lines.append((help>0?((Var)("- Der Spieler hat der Insel schon %d Mal geholfen."))%help:((Var)("- Der Spieler ist hier noch fremd."))));
		if(i>=SimFolk.NEIGHBOR&&i<SimFolk.VENDOR)lines.append("- Wichtig: "+SimGossip.errand_line(id,i-SimFolk.NEIGHBOR,SimBook.errand(ctx.d,id)));
		if(T(person.has("trade")))lines.append("- Du arbeitest im Werfthafen des Spielers und nennst ihn Chef. Stand der Arbeit: "+SimStaff.report(ctx.d,(int)toint(person["trade"]).I));
		if(T(answer.fact)){
			lines.append("Zutreffende Auskunft auf den letzten Satz, sag sie in deinen Worten und ändere keine Namen, Zahlen und Richtungen: "+answer.say_);
		}
		if(T(leaving)||answer.do_=="bye")lines.append("Der Spieler verabschiedet sich. Verabschiede dich kurz.");
		return ((Var)("\n")).join(lines);
	}
}
}
