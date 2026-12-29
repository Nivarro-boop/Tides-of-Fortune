#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Stimme und Gehör: nimmt das Mikrofon auf, erkennt Sätze, lässt Bewohner sprechen. Das Mikrofon ist nur offen, solange ein Gespräch läuft und der Spieler es eingeschaltet hat. Aufnahmen liegen kurz in einem eigenen Ordner, werden nach dem Erkennen gelöscht und verlassen den PC nie.</summary>
public sealed class VoiceVoice : Node
{
	public const long OFF=0,READY=OFF+1,HEARING=READY+1,RECOGNIZING=HEARING+1;
	public const long RATE=16000;
	public const long CHUNK=320;
	public const double LONGEST=14.0;
	public static readonly Var FILES=A("speaker.ps1","listener.py");
	public Var heard=new Signal("heard");
	public Var changed=new Signal("changed");
	public Var options=D();
	public Var folder="";
	public Var speaker=D();
	public Var listener=D();
	public Var voices=A();
	public Var windows_ears=false;
	public Var whisper="";
	// Ergebnis der Suche nach Python: "" unbekannt, "-" nicht vorhanden, sonst Pfad.
	public Var python="";
	public Var state;
	public Var active=false;
	// Freihändig wartet auf Sprache, sonst nimmt die gehaltene Leertaste auf.
	public Var push=false;
	public Var level=0.0;
	public Var noise=0.006;
	public Var pending;
	public Var ring=A();
	public Var take;
	public Var loud=0;
	public Var quiet=0.0;
	public Var length=0.0;
	public Var resample=0.0;
	public Var counter=0;
	public Var jobs=D();
	public Var queue=A();
	public Var player;
	public Var shouts=A();
	public Var shout_cache=D();
	public Var hint="";
	public Var problem="";
	public Var idle=0.0;
	public Var asked_at=0.0;
	public Var waiting="";
	public Var mute_until=0.0;
	// Eigene Stimme des Spiels (KI). Fällt sie aus, sprechen die Windows-Stimmen.
	static bool Brain=>Mouth.Now!=null&&!Mouth.Now.Failed;
	bool stumm;
	double early=4.0;

	public VoiceVoice()
	{
		hooks|=Hook.process;
		state=OFF;
		pending=PackF();
		take=PackB();
	}
	public static VoiceVoice New()=>new VoiceVoice();

	public override Var _ready()
	{
		name="Voice";
		player=_mouth();
		return default;
	}

	public Var _mouth()
	{
		Var p=(Var)new AudioStreamPlayer3D();
		add_child(p);
		p.unit_size=7.0;
		p.max_distance=34.0;
		p.panning_strength=0.6;
		p.attenuation_filter_cutoff_hz=20500.0;
		return p;
	}

	public Var _prepare()
	{
		if(folder!="")return tobool(true);
		if(OS.get_name()!="Windows"){
			problem="Stimmen gibt es nur unter Windows.";
			return tobool(false);
		}
		Var root="user://voice/";
		DirAccess.make_dir_recursive_absolute(root);
		// Ordner beendeter Spiele aufräumen.
		foreach(Var old in Iter(DirAccess.get_directories_at(root))){
			if(T(old.is_valid_int())&&!T(OS.is_process_running(toint(old))))_wipe(root+old);
		}
		Var place_=root+str(OS.get_process_id())+"/";
		if(DirAccess.make_dir_recursive_absolute(place_)!=K.OK){
			problem="Der Ordner für Stimmen lässt sich nicht anlegen.";
			return tobool(false);
		}
		foreach(Var file in Iter(FILES)){
			Var @out=FileAccess.open(place_+file,FileAccess.WRITE);
			if(@out==Nil){
				problem="Die Sprachausgabe lässt sich nicht einrichten.";
				return tobool(false);
			}
			// PowerShell 5 liest Umlaute nur mit Kennung am Dateianfang richtig.
			if(T(file.ends_with(".ps1")))@out.store_buffer(PackB(A(239,187,191)));
			@out.store_buffer(FileAccess.get_file_as_bytes("res://game/voice/"+file));
			@out.close();
		}
		folder=place_;
		return tobool(true);
	}

	public static Var _wipe(Var path)
	{
		foreach(Var file in Iter(DirAccess.get_files_at(path)))DirAccess.remove_absolute(path+"/"+file);
		DirAccess.remove_absolute(path);
		return default;
	}

	public static Var _run(Var program,Var arguments)
	{
		Var pipe=OS.execute_with_pipe(program,arguments,false);
		if(T(pipe.is_empty()))return D();
		pipe.text=PackB();
		pipe.ready_=false;
		pipe.since=Time.get_ticks_msec();
		return pipe;
	}

	public Var _start_speaker()
	{
		if(Brain){
			Mouth.Now.Warm();
			return default;
		}
		_start_windows();
		return default;
	}

	public Var _start_windows()
	{
		if(!T(speaker.is_empty())||!T(_prepare()))return default;
		speaker=_run("powershell.exe",A("-NoProfile","-NonInteractive","-ExecutionPolicy","RemoteSigned","-File",ProjectSettings.globalize_path(folder+"speaker.ps1")));
		if(T(speaker.is_empty()))problem="Die Windows-Stimmen starten nicht.";
		return default;
	}

	public Var _start_listener()
	{
		if(!T(listener.is_empty())||whisper=="-"||!T(_prepare()))return default;
		// -P: Python lädt keine Module aus dem Ordner der Aufnahmen. Ohne Python bleibt die Windows-Erkennung.
		listener=_run("python.exe",A("-X","utf8","-P",ProjectSettings.globalize_path(folder+"listener.py")));
		if(T(listener.is_empty()))whisper="-";
		return default;
	}

	public Var _stop(Var process)
	{
		if(T(process.is_empty()))return default;
		process.stdio.close();
		process.stderr.close();
		if(T(OS.is_process_running(process.pid)))OS.kill(process.pid);
		process.clear();
		return default;
	}

	public Var shutdown()
	{
		listen(false);
		hush();
		_stop(listener);
		_stop(speaker);
		if(folder!="")_wipe(folder.trim_suffix("/"));
		folder="";
		return default;
	}

	public override Var _exit_tree()
	{
		shutdown();
		return default;
	}

	public Var _poll(Var process)
	{
		if(T(process.is_empty()))return A();
		Var lines=A();
		Var data=process.stdio.get_buffer(8192);
		if(!T(data.is_empty())){
			process.text.append_array(data);
			while(true){
				Var end=process.text.find(10);
				if(end<0)break;
				lines.append(process.text.slice(0,end).get_string_from_utf8().strip_edges(false,true).split("\t"));
				process.text=process.text.slice(end+1);
			}
		}
		// Fehlertexte abholen, damit die Leitung nicht vollläuft.
		process.stderr.get_buffer(4096);
		return lines;
	}

	public Var _send(Var process,Var fields)
	{
		process.stdio.store_buffer(((((Var)("\t")).join(fields.map(Lam(_q2=>{Var f=Arg(_q2,0);return str(f);})))+"\n")).to_utf8_buffer());
		process.stdio.flush();
		return default;
	}

	public static Var _pack(Var text)
	{
		return Marshalls.utf8_to_base64(text);
	}

	public override Var _process(Var dt)
	{
		dt=tofloat(dt);
		idle+=dt;
		_brain_says();
		// Das Sprachmodell lädt früh im Hintergrund, damit der erste Satz sofort kommt.
		if(early>0.0){
			early-=dt.R;
			if(early<=0.0&&Brain&&T(options.get("voices",true))&&DisplayServer.get_name()!="headless")Mouth.Now.Warm();
		}
		foreach(Var part in Iter(_poll(speaker)))_speaker_says(part);
		foreach(Var part2 in Iter(_poll(listener)))_listener_says(part2);
		if(idle>1.0){
			idle=0.0;
			_watch();
		}
		if(waiting!=""&&(T(listener.is_empty())||T(listener.ready_))){
			Var file=waiting;
			waiting="";
			recognize(file);
		}
		_capture();
		_play_next();
		if(state==RECOGNIZING&&Time.get_ticks_msec()-asked_at>25000){
			problem="Die Spracherkennung antwortet nicht.";
			_forget();
			_set_state(READY);
		}
		return default;
	}

	/// <summary>Laufende Erkennung samt Aufnahme verwerfen. Kommt die Antwort doch noch, gehört sie nicht zum nächsten Satz oder Gespräch.</summary>
	void _forget()
	{
		foreach(Var id in Iter(jobs.keys())){
			if(jobs[id].kind!="hear")continue;
			DirAccess.remove_absolute(jobs[id].file_);
			jobs.erase(id);
		}
		if(waiting!="")DirAccess.remove_absolute(waiting);
		waiting="";
	}

	// Abgestürzte Helfer erkennen, damit kein Gespräch hängen bleibt.
	public Var _watch()
	{
		if(!T(listener.is_empty())&&!T(OS.is_process_running(listener.pid))){
			_stop(listener);
			whisper="-";
			if(state==RECOGNIZING)_set_state(READY);
			changed.emit();
		}
		if(!T(speaker.is_empty())&&!T(OS.is_process_running(speaker.pid))){
			_stop(speaker);
			voices.clear();
			queue.clear();
			windows_ears=false;
			problem="Die Windows-Stimmen sind ausgefallen.";
			if(state==RECOGNIZING)_set_state(READY);
			changed.emit();
		}
		return default;
	}

	public Var _speaker_says(Var part)
	{
		part=PackS(part);
		{
			Var t1_=part[0];
			if(t1_=="READY"){
				speaker.ready_=true;
				windows_ears=part[1]=="1";
				voices=A();
				if(part.size()>2){
					foreach(Var entry in Iter(part[2].split("|",false))){
						Var pair=entry.split(":");
						voices.append(D("name",pair[0],"female",pair[-1]=="Female"));
					}
				}
				if(T(voices.is_empty())&&!Brain)problem="Windows hat keine deutsche Stimme. Einstellungen, Zeit und Sprache, Sprache: Deutsch hinzufügen.";
				changed.emit();
			}
			else if(t1_=="SAID"){
				Var id=toint(part[1]);
				if(T(jobs.has(id))){
					{Var t2_=jobs[id];t2_.stream=AudioStreamWAV.load_from_file(jobs[id].file_);}
					DirAccess.remove_absolute(jobs[id].file_);
					{Var t3_=jobs[id];t3_.done=true;}
				}
			}
			else if(t1_=="HEARD")_understood(toint(part[1]),(part.size()>2&&part[2]!=""?Marshalls.base64_to_utf8(part[2]):((Var)"")));
			else if(t1_=="ERROR")_failed(toint(part[1]));
		}
		return default;
	}

	public Var _listener_says(Var part)
	{
		part=PackS(part);
		{
			Var t4_=part[0];
			if(t4_=="READY"){
				listener.ready_=true;
				whisper=part[1];
				changed.emit();
			}
			else if(t4_=="MISSING"){
				whisper="-";
				_stop(listener);
				changed.emit();
			}
			else if(t4_=="HEARD")_understood(toint(part[1]),(part.size()>2&&part[2]!=""?Marshalls.base64_to_utf8(part[2]):((Var)"")));
			else if(t4_=="ERROR")_failed(toint(part[1]));
		}
		return default;
	}

	public Var _understood(Var id,Var text)
	{
		id=toint(id);
		if(!T(jobs.has(id)))return default;
		DirAccess.remove_absolute(jobs[id].file_);
		jobs.erase(id);
		if(state==RECOGNIZING)_set_state(READY);
		heard.emit(text.strip_edges());
		return default;
	}

	public Var _failed(Var id)
	{
		id=toint(id);
		if(!T(jobs.has(id)))return default;
		Var job=jobs[id];
		DirAccess.remove_absolute(job.file_);
		if(job.kind=="hear"){
			jobs.erase(id);
			if(state==RECOGNIZING)_set_state(READY);
			heard.emit("");
		}
		else {job.done=true;}
		return default;
	}

	public Var available()
	{
		return tobool(Brain?Mouth.Now.Ready:!T(voices.is_empty()));
	}

	// Stimme, Tonhöhe und Tempo gehören fest zur Person.
	public Var _voice_of(Var person)
	{
		Var female=person.get("female",false);
		Var fit=voices.filter(Lam(_q2=>{Var v=Arg(_q2,0);return (Var)(v.female==((Var)((T(female)||person.job==SimFolk.CHILD))));}));
		if(T(fit.is_empty()))fit=voices;
		Var mark=absi(hash(A(person.name_,person.title_)));
		Var pitch=mark%23-11;
		Var rate=0.98+(toint(mark/23.0)%13)*0.012;
		if(person.job==SimFolk.CHILD){
			pitch=30+mark%12;
			rate=1.1;
		}
		else if(person.job==SimFolk.ELDER){
			pitch-=9;
			rate=0.88;
		}
		return A(fit[toint(mark/7.0)%fit.size()].name_,pitch,rate);
	}

	// Fertige Sätze der KI abholen.
	void _brain_says()
	{
		if(Mouth.Now==null)return;
		if(Mouth.Now.Failed&&!stumm){
			stumm=true;
			_start_windows();
		}
		foreach(Var id in Iter(jobs.keys())){
			Var job=jobs[id];
			if(!T(job.has("brain"))||T(job.done))continue;
			if(T(job.get("dropped",false))){
				Mouth.Now.Drop((int)job.brain.I);
				job.done=true;
			}
			else if(Mouth.Now.Take((int)job.brain.I,out Var stream)){
				job.stream=stream;
				job.done=true;
			}
		}
	}

	// Wer mit welcher Stimme spricht (Besetzung in tools/voice/cast.py), dazu eine kleine Abweichung der Tonhöhe. Beides gehört fest zur Person.
	// 0 Schiffsjunge, 1 alter Seebär, 2 Wirt, 3 Schmuggler, 4 Wache, 5 Kapitänin, 6 Marktfrau, 7 Großmutter, 8 Wahrsagerin, 9 Wirtin, 10 Junge, 11 Mädchen, 12 Corvin.
	public static Var brain_voice(Var person)
	{
		bool female=T(person.get("female",false));
		long job=person.job.I,mark=absi(hash(A(person.name_,person.title_))).I;
		if(person.name_=="Corvin")return A(12,1.0);
		if(T(person.has("cast")))return A(person["cast"],1.0);
		double deep=0.965+mark%17/16.0*0.07;
		if(job==SimFolk.CHILD)return A(female?11:10,deep+0.03);
		Var fit;
		if(job==SimFolk.ELDER)fit=female?A(7):A(1);
		else if(job==SimFolk.GUARD||job==SimFolk.SMITH)fit=female?A(5,9):A(4);
		else if(job==SimFolk.TRADER)fit=female?A(6,9,8):A(3,2);
		else if(job==SimFolk.COOK)fit=female?A(9,6):A(2);
		else if(job==SimFolk.SAILOR||job==SimFolk.FISHER)fit=female?A(5,6):A(0,1,4);
		else fit=female?A(6,8,9,5):A(0,2,3,1);
		return A(fit[mark/17%fit.size().I],deep);
	}

	public Var _order(Var person,Var text)=>_order(person,text,((Var)true));
	public Var _order(Var person,Var text,Var first)
	{
		counter+=1;
		if(Brain){
			Var v=brain_voice(person);
			jobs[counter]=D("kind","say","file","","done",false,"stream",Nil,"brain",Mouth.Now.Say(text.Str,(int)v[0].I,(float)v[1].R,T(first)));
			return toint(counter);
		}
		Var file=ProjectSettings.globalize_path(folder+((Var)("say%d.wav"))%counter);
		Var tone=_voice_of(person);
		jobs[counter]=D("kind","say","file",file,"done",false,"stream",Nil);
		_send(speaker,A("SAY",counter,tone[0],(tone[1]>=0?((Var)("+%d")):((Var)("%d")))%tone[1],((Var)("%.2f"))%tone[2],file,_pack(text)));
		return toint(counter);
	}

	// Satz im laufenden Gespräch. began wird aufgerufen, wenn er hörbar beginnt.
	public Var say(Var person,Var text)=>say(person,text,callable());
	public Var say(Var person,Var text,Var began)
	{
		if(text.strip_edges()=="")return default;
		Var ready=T(options.get("voices",true))&&(Brain||T(available())&&!T(speaker.is_empty())&&T(speaker.ready_));
		queue.append(D("id",(T(ready)?_order(person,text):((Var)(-1))),"text",text,"began",began,"hold",clampf(text.length()*0.052,1.2,9.0)));
		return default;
	}

	// Fertige Aufnahme abspielen, etwa Corvins Erzählung.
	public Var play(Var stream)
	{
		queue.append(D("id",-1,"text","","began",callable(),"hold",0.0,"stream",stream));
		return default;
	}

	public Var speaking()
	{
		return tobool(!T(queue.is_empty())||T(player.playing));
	}

	public Var hush()
	{
		foreach(Var item in Iter(queue)){
			if(item.id>=0&&T(jobs.has(item.id))){{Var t5_=jobs[item.id];t5_.dropped=true;}}
		}
		queue.clear();
		if(T(player)){
			player.stop();
			player.stream=Nil;
		}
		mute_until=0.0;
		return default;
	}

	public Var _play_next()
	{
		foreach(Var id in Iter(jobs.keys())){
			if(T(jobs[id].get("dropped",false))&&T(jobs[id].done))jobs.erase(id);
		}
		Var now=Time.get_ticks_msec()/1000.0;
		if(T(player.playing)||now<mute_until||T(queue.is_empty()))return default;
		Var item=queue[0];
		if(item.id>=0&&T(jobs.has(item.id))&&!T(jobs[item.id].done))return default;
		queue.pop_front();
		Var stream=(item.id>=0&&T(jobs.has(item.id))?jobs[item.id].stream:item.get("stream",Nil));
		jobs.erase(item.id);
		Var span=item.hold_;
		if(T(stream)){
			span=stream.get_length();
			player.stream=stream;
			player.volume_db=linear_to_db(maxf(0.0001,options.volume*options.get("speech",0.9)*1.5));
			player.play();
		}
		else {mute_until=now+span;}
		if(T(item.began.is_valid()))item.began.call(item.text,span);
		return default;
	}

	public Var place(Var at)
	{
		player.global_position=at;
		return default;
	}

	// Kurzer Zuruf auf der Straße, höchstens einer zugleich. Häufige Rufe bleiben im Speicher.
	public Var shout(Var person,Var text,Var at)
	{
		if(!T(options.get("voices",true))||T(speaking()))return default;
		if(Brain?!Mouth.Now.Ready:T(speaker.is_empty())){
			_start_speaker();
			return default;
		}
		if(!T(available())||shouts.size()>0)return default;
		Var key=hash(A(person.name_,person.title_,text));
		Var item=D("key",key,"at",at,"id",-1,"age",Time.get_ticks_msec());
		if(!T(shout_cache.has(key)))item.id=_order(person,text.replace("♪","").strip_edges(),((Var)false));
		shouts.append(item);
		return default;
	}

	public Var _street()
	{
		foreach(Var _item in Iter(shouts.duplicate())){
			Var item=_item;
			if(item.id>=0){
				if(!T(jobs.has(item.id))){
					shouts.erase(item);
					continue;
				}
				if(!T(jobs[item.id].done))continue;
				if(T(jobs[item.id].stream)){
					if(shout_cache.size()>48)shout_cache.erase(shout_cache.keys()[0]);
					shout_cache[item.key_]=jobs[item.id].stream;
				}
				jobs.erase(item.id);
				item.id=-1;
			}
			shouts.erase(item);
			if(!T(shout_cache.has(item.key_))||T(speaking())||Time.get_ticks_msec()-item.age>1500)continue;
			Var mouth=_mouth();
			mouth.stream=shout_cache[item.key_];
			mouth.volume_db=linear_to_db(maxf(0.0001,options.volume*options.get("speech",0.9)*0.8));
			mouth.global_position=item.at_;
			mouth.finished.connect(mouth.queue_free_);
			mouth.play();
		}
		return default;
	}

	public Var _set_state(Var value)
	{
		value=toint(value);
		if(state==value)return default;
		state=value;
		changed.emit();
		return default;
	}

	// Vorwärmen: Helfer brauchen beim ersten Start bis zu vier Sekunden.
	public Var warm(Var ears)
	{
		ears=tobool(ears);
		_start_speaker();
		if(T(ears)){
			// Die Windows-Helfer erkennen Sprache, falls die genaue Erkennung fehlt.
			_start_windows();
			_start_listener();
		}
		return default;
	}

	public Var can_hear()
	{
		return tobool(T(windows_ears)||!T(listener.is_empty())&&T(listener.ready_));
	}

	public Var listen(Var on)
	{
		on=tobool(on);
		if(on==active)return default;
		active=on;
		level=0.0;
		_reset_take();
		if(T(on)){
			warm(true);
			Var error=AudioServer.set_input_device_active(true);
			if(error!=K.OK){
				active=false;
				problem="Kein Mikrofon gefunden oder Windows verbietet den Zugriff.";
				_set_state(OFF);
				changed.emit();
				return default;
			}
			problem="";
			_set_state(READY);
		}
		else{
			AudioServer.set_input_device_active(false);
			_forget();
			_set_state(OFF);
		}
		return default;
	}

	public Var _reset_take()
	{
		take=PackB();
		pending=PackF();
		ring.clear();
		loud=0;
		quiet=0.0;
		length=0.0;
		return default;
	}

	// Sprechtaste (Leertaste) gedrückt oder losgelassen.
	public Var hold(Var down)
	{
		down=tobool(down);
		if(!T(active))return default;
		if(T(down)&&state==READY){
			hush();
			_reset_take();
			push=true;
			_set_state(HEARING);
		}
		else if(!T(down)&&T(push)){
			push=false;
			if(state==HEARING)_finish_take();
		}
		return default;
	}

	public Var _capture()
	{
		_street();
		if(!T(active))return default;
		Var count=AudioServer.get_input_frames_available();
		if(count<=0)return default;
		feed(AudioServer.get_input_frames(count),AudioServer.get_input_mix_rate());
		return default;
	}

	// Rohton (auch aus Tests) auf 16 kHz mono bringen und in Stücken von 20 ms prüfen.
	public Var feed(Var frames,Var rate)
	{
		frames=Pack2(frames);rate=tofloat(rate);
		Var step=rate/RATE;
		Var i=resample;
		while(i<frames.size()){
			Var last=mini(frames.size(),toint(i+step));
			Var sum=0.0;
			Var n=0;
			for(long _k=L(toint(i)),_ke=L(maxi(toint(i)+1,last));_k<_ke;_k++){
				Var k=_k;
				sum+=frames[k].x+frames[k].y;
				n+=1;
			}
			pending.append(sum*0.5/n);
			i+=step;
		}
		resample=i-frames.size();
		Var at=0;
		while(pending.size()-at>=CHUNK){
			_chunk(pending.slice(at,at+CHUNK));
			at+=CHUNK;
		}
		pending=pending.slice(at);
		return default;
	}

	public Var _chunk(Var part)
	{
		part=PackF(part);
		Var power=0.0;
		foreach(Var x in Iter(part))power+=x*x;
		power=sqrt(power/CHUNK);
		level=lerpf(level,clampf(power*9.0,0.0,1.0),0.35);
		if(state==RECOGNIZING||T(speaking())&&!T(push)){
			// Der Bewohner redet oder denkt: nicht auf den eigenen Lautsprecher hören.
			ring.clear();
			loud=0;
			return default;
		}
		Var bytes=PackB();
		bytes.resize(CHUNK*2);
		foreach(Var i in Iter(CHUNK))bytes.encode_s16(i*2,clampi(roundi(part[i]*32767.0),-32768,32767));
		if(state==READY){
			// Grundrauschen langsam lernen, damit Lüfter und Tastatur nicht als Sprache zählen.
			Var gate=maxf(0.011,noise*3.2);
			if(power<gate)noise=lerpf(noise,power,0.04);
			else {noise=minf(noise*1.004,0.03);}
			ring.append(bytes);
			if(ring.size()>18)ring.pop_front();
			loud=(power>gate?loud+1:maxi(0,loud-1));
			if(loud>=4&&T(options.get("handsfree",true))){
				foreach(Var old in Iter(ring))take.append_array(old);
				ring.clear();
				length=0.0;
				quiet=0.0;
				_set_state(HEARING);
			}
		}
		else if(state==HEARING){
			take.append_array(bytes);
			length+=0.02;
			quiet=(power<maxf(0.009,noise*2.3)?quiet+0.02:((Var)0.0));
			if(length>LONGEST||!T(push)&&quiet>0.75)_finish_take();
		}
		return default;
	}

	public Var _finish_take()
	{
		Var data=take;
		Var spoken=length-quiet;
		_reset_take();
		if(spoken<0.22||folder==""){
			_set_state(READY);
			return default;
		}
		counter+=1;
		Var file=folder+((Var)("hear%d.wav"))%counter;
		Var wav=(Var)new AudioStreamWAV();
		wav.format_=AudioStreamWAV.FORMAT_16_BITS;
		wav.mix_rate_=RATE;
		wav.data=data;
		if(wav.save_to_wav(file)!=K.OK){
			_set_state(READY);
			return default;
		}
		recognize(ProjectSettings.globalize_path(file));
		return default;
	}

	public Var recognize(Var file)
	{
		// Die genaue Erkennung braucht beim ersten Mal ein paar Sekunden zum Laden. Der Satz wartet so lange.
		if(!T(listener.is_empty())&&!T(listener.ready_)){
			waiting=file;
			asked_at=Time.get_ticks_msec();
			_set_state(RECOGNIZING);
			return default;
		}
		counter+=1;
		jobs[counter]=D("kind","hear","file",file,"done",false);
		asked_at=Time.get_ticks_msec();
		if(!T(listener.is_empty())&&T(listener.ready_))_send(listener,A("HEAR",counter,file,_pack(hint)));
		else if(T(windows_ears))_send(speaker,A("HEAR",counter,file,hint==VoiceCrew.HINT?"CREW":"DIALOG"));
		else{
			jobs.erase(counter);
			DirAccess.remove_absolute(file);
			problem=(!T(listener.is_empty())?((Var)("Die Spracherkennung startet noch. Bitte gleich noch einmal.")):((Var)("Auf diesem PC fehlt die deutsche Spracherkennung.")));
			_set_state(READY);
			changed.emit();
			return default;
		}
		_set_state(RECOGNIZING);
		return default;
	}
}
}
