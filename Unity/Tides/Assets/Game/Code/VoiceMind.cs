#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Sprachmodell der Bewohner. Es läuft über Ollama auf dem eigenen PC. Kein Satz geht ins Internet. Ohne Ollama oder Modell antwortet VoiceWits.cs allein.</summary>
public sealed class VoiceMind : Node
{
	public const long UNKNOWN=0,MISSING=UNKNOWN+1,SLEEPING=MISSING+1,EMPTY=SLEEPING+1,READY=EMPTY+1,PULLING=READY+1;
	public static readonly Var HOST="127.0.0.1";
	public const long PORT=11434;
	// Empfohlenes Modell: gutes Deutsch bei kleiner Größe.
	public static readonly Var MODEL="gemma3:4b";
	public static readonly Var MODEL_SIZE="3,3 GB";
	public static readonly Var KNOWN=A("gemma3","gemma4","qwen3.5","qwen3","llama3.2","llama3.1","mistral","ministral","phi4-mini","aya");
	public Var sentence=new Signal("sentence");
	public Var finished=new Signal("finished");
	public Var changed=new Signal("changed");
	public Var options=D();
	public Var status;
	public Var model="";
	public Var port;
	public Var server=-1;
	public Var probe;
	public Var talk;
	public Var load_line;
	public Var pull;
	public Var progress=0.0;
	public Var note="";
	public Var buffer="";
	public Var sentences=0;
	public Var got=false;
	public Var retry=0.0;
	public Var tries=0;
	public Var pull_wanted=false;

	public VoiceMind()
	{
		hooks|=Hook.process;
		status=UNKNOWN;
		port=PORT;
	}
	public static VoiceMind New()=>new VoiceMind();

	public override Var _ready()
	{
		name="Mind";
		return default;
	}

	public Var ready()
	{
		return tobool(status==READY&&T(options.get("brain",true)));
	}

	public static Var program()
	{
		Var path=OS.get_environment("LOCALAPPDATA")+"/Programs/Ollama/ollama.exe";
		return (T(FileAccess.file_exists(path))?path:((Var)""));
	}

	public static Var has_models()
	{
		Var root=OS.get_environment("OLLAMA_MODELS");
		if(root=="")root=OS.get_environment("USERPROFILE")+"/.ollama/models";
		return tobool(T(DirAccess.dir_exists_absolute(root+"/manifests"))&&!T(DirAccess.get_directories_at(root+"/manifests").is_empty()));
	}

	public Var check()
	{
		if(probe==Nil){
			probe=(Var)VoiceMind_Line.New();
			probe.open(port,"/api/tags");
		}
		return default;
	}

	public Var _set_status(Var value)
	{
		value=toint(value);
		if(status==value)return default;
		status=value;
		changed.emit();
		return default;
	}

	// Ollama nur dann selbst starten, wenn ein Modell da ist oder der Spieler eines laden will. Beim Beenden stoppt das
	// Spiel genau diesen Prozess wieder, ein schon laufendes Ollama bleibt unberührt.
	public Var _wake()
	{
		if(server>0||program()==""||port!=PORT)return default;
		server=OS.create_process(program(),A("serve"),false);
		tries=0;
		retry=0.8;
		return default;
	}

	public override Var _process(Var dt)
	{
		dt=tofloat(dt);
		if(retry>0.0){
			retry-=dt;
			if(retry<=0.0)check();
		}
		_poll_probe();
		_poll_pull();
		if(T(load_line)){
			load_line.poll();
			if(T(load_line.closed))load_line=Nil;
		}
		_poll_talk();
		return default;
	}

	public Var _poll_probe()
	{
		if(probe==Nil)return default;
		Var lines=probe.poll();
		if(!T(probe.closed)&&T(lines.is_empty())&&Time.get_ticks_msec()-probe.started<3000)return default;
		Var data=(!T(lines.is_empty())?JSON.parse_string(((Var)"").join(lines)):Nil);
		probe.stop();
		probe=Nil;
		if(type_of(data)==K.TYPE_DICTIONARY&&type_of(data.get("models"))==K.TYPE_ARRAY){
			Var names=data.models.map(Lam(_q2=>{Var m=Arg(_q2,0);return str(m.get("name",""));}));
			model=_choose(names);
			_set_status((T(pull)?((Var)PULLING):(model!=""?((Var)READY):((Var)EMPTY))));
			if(T(pull_wanted))download();
			return default;
		}
		if(server>0&&tries<12){
			tries+=1;
			retry=0.7;
			return default;
		}
		if(program()=="")_set_status(MISSING);
		else if((T(has_models())||T(pull_wanted))&&T(options.get("brain",true))&&server<0)_wake();
		else {_set_status((T(has_models())?((Var)SLEEPING):((Var)EMPTY)));}
		return default;
	}

	public Var _choose(Var names)
	{
		if(In(MODEL,names))return MODEL;
		foreach(Var family in Iter(KNOWN)){
			foreach(Var n in Iter(names)){
				if(T(n.begins_with(family))&&!T(n.contains("embed"))&&!T(n.contains(":cloud"))&&!T(n.ends_with("-cloud")))return n;
			}
		}
		return (Var)("");
	}

	public Var warm()
	{
		if(T(ready())&&load_line==Nil&&talk==Nil){
			load_line=(Var)VoiceMind_Line.New();
			load_line.open(port,"/api/generate",JSON.stringify(D("model",model,"keep_alive","10m")));
		}
		return default;
	}

	public Var download()
	{
		if(T(pull))return default;
		if(status!=EMPTY&&status!=READY){
			pull_wanted=true;
			note="Ollama startet …";
			if(server<0&&probe==Nil)check();
			return default;
		}
		pull_wanted=false;
		progress=0.0;
		note="Download beginnt …";
		pull=(Var)VoiceMind_Line.New();
		pull.open(port,"/api/pull",JSON.stringify(D("model",MODEL,"stream",true)));
		_set_status(PULLING);
		return default;
	}

	public Var _poll_pull()
	{
		if(pull==Nil)return default;
		Var error="";
		foreach(Var line in Iter(pull.poll())){
			Var data=JSON.parse_string(line);
			if(type_of(data)!=K.TYPE_DICTIONARY)continue;
			if(T(data.has("error")))error=str(data.error_);
			if(tofloat(data.get("total",0))>0.0)progress=tofloat(data.get("completed",0))/tofloat(data.total);
			note=(tofloat(data.get("total",0))>0.0?((Var)("%d %% geladen"))%roundi(progress*100.0):((Var)("Modell wird geprüft …")));
		}
		if(T(pull.closed)){
			Var broken=T(pull.failed)||error!="";
			pull=Nil;
			note=(T(broken)?((Var)("Download fehlgeschlagen. Prüfe Internet und freien Speicher.")):((Var)""));
			status=UNKNOWN;
			check();
			changed.emit();
		}
		return default;
	}

	public Var ask(Var system,Var history,Var text)
	{
		cancel();
		Var messages=A(D("role","system","content",system));
		foreach(Var entry in Iter(history))messages.append(D("role",entry[0],"content",entry[1]));
		messages.append(D("role","user","content",text));
		buffer="";
		sentences=0;
		got=false;
		talk=(Var)VoiceMind_Line.New();
		talk.open(port,"/api/chat",JSON.stringify(D("model",model,"stream",true,"think",false,"keep_alive","10m","messages",messages,"options",D("num_predict",130,"num_ctx",4096,"temperature",0.8,"top_p",0.9,"repeat_penalty",1.12))));
		return default;
	}

	public Var busy()
	{
		return tobool(talk!=Nil);
	}

	public Var cancel()
	{
		if(T(talk))talk.stop();
		talk=Nil;
		return default;
	}

	public Var _poll_talk()
	{
		if(talk==Nil)return default;
		Var complete=false;
		foreach(Var line in Iter(talk.poll())){
			Var data=JSON.parse_string(line);
			if(type_of(data)!=K.TYPE_DICTIONARY)continue;
			if(T(data.has("error"))){
				talk.failed=true;
				talk.closed=true;
				break;
			}
			buffer+=str(data.get("message",D()).get("content",""));
			if(T(data.get("done",false)))complete=true;
		}
		_split(complete);
		if(sentences>=4)complete=true;
		Var waited=Time.get_ticks_msec()-talk.started;
		if(T(complete)||T(talk.closed)||waited>(T(got)?((Var)45000):((Var)25000))){
			Var ok=got;
			cancel();
			finished.emit(ok);
		}
		return default;
	}

	public Var _split(Var all)
	{
		all=tobool(all);
		while(sentences<4){
			Var cut=-1;
			for(long _i=10,_ie=L(buffer.length()-(T(all)?((Var)0):((Var)1)));_i<_ie;_i++){
				Var i=_i;
				if(In(buffer[i],A(".","!","?","…"))&&(i+1>=buffer.length()||In(buffer[i+1],A(" ","\n","“","\"")))&&!((buffer[i]=="."&&T(buffer[i-1].is_valid_int())))){
					cut=i+1;
					break;
				}
			}
			if(cut<0){
				if(!T(all))return default;
				cut=buffer.length();
			}
			Var part=clean(buffer.substr(0,cut));
			buffer=buffer.substr(cut);
			if(part.length()>1){
				sentences+=1;
				got=true;
				sentence.emit(part);
			}
			if(buffer.strip_edges()==""||cut==0)return default;
		}
		return default;
	}

	// Nur sprechbarer Text: keine Regieanweisungen, Zeichen oder Namen am Satzanfang.
	public static Var clean(Var text)
	{
		foreach(Var pattern in Iter(A("(?s)<think>.*?(</think>|$)","\\*[^*]*\\*","\\([^)]*\\)","\\[[^\\]]*\\]","https?://\\S+"))){
			text=RegEx.create_from_string(pattern).sub(text," ",true);
		}
		text=RegEx.create_from_string("^\\s*[A-ZÄÖÜ][a-zäöüß]+:\\s").sub(text,"");
		Var @out="";
		foreach(Var ch in Iter(text)){
			Var code=ch.unicode_at(0);
			if(code<8192&&!In(ch,A("*","#","_","`","~","|","<",">","\"","„","“"))||In(ch,A("…","–","’")))@out+=ch;
		}
		return (((Var)(" ")).join(@out.replace("\n"," ").split(" ",false))).strip_edges();
	}

	public Var shutdown()
	{
		foreach(Var line in Iter(A(probe,talk,load_line,pull))){
			if(T(line))line.stop();
		}
		probe=Nil;
		talk=Nil;
		load_line=Nil;
		pull=Nil;
		// Nur den selbst gestarteten Dienst samt seinen Kindprozessen beenden.
		if(server>0&&T(OS.is_process_running(server)))OS.create_process("taskkill.exe",A("/T","/F","/PID",str(server)),false);
		server=-1;
		return default;
	}

	public override Var _exit_tree()
	{
		shutdown();
		return default;
	}
}

public sealed class VoiceMind_Line : RefCounted
{
	// Eine Anfrage mit fortlaufender Antwort (eine JSON-Zeile je Stück).
	public Var http=(Var)new HTTPClient();
	public Var path="";
	public Var method;
	public Var body="";
	public Var sent=false;
	public Var text;
	public Var failed=false;
	public Var closed=false;
	public Var code=0;
	public Var started;

	public VoiceMind_Line()
	{
		method=HTTPClient.METHOD_GET;
		text=PackB();
		started=Time.get_ticks_msec();
	}
	public static VoiceMind_Line New()=>new VoiceMind_Line();

	public Var open(Var port,Var where)=>open(port,where,((Var)""));
	public Var open(Var port,Var where,Var content)
	{
		port=toint(port);
		path=where;
		body=content;
		method=(content!=""?((Var)HTTPClient.METHOD_POST):((Var)HTTPClient.METHOD_GET));
		failed=http.connect_to_host(VoiceMind.HOST,port)!=K.OK;
		closed=failed;
		return default;
	}

	public Var poll()
	{
		Var lines=A();
		if(T(closed))return lines;
		http.poll();
		{
			Var t1_=http.get_status();
			if(t1_==HTTPClient.STATUS_CONNECTED){
				if(!T(sent)){
					sent=true;
					failed=http.request(method,path,A("Content-Type: application/json"),body)!=K.OK;
					closed=failed;
				}
				else {closed=true;}
			}
			else if(t1_==HTTPClient.STATUS_BODY){
				code=http.get_response_code();
				for(long _i=0,_ie=32;_i<_ie;_i++){
					Var i=_i;
					Var part=http.read_response_body_chunk();
					if(T(part.is_empty()))break;
					text.append_array(part);
				}
			}
			else if(t1_==HTTPClient.STATUS_CANT_CONNECT||t1_==HTTPClient.STATUS_CANT_RESOLVE||t1_==HTTPClient.STATUS_CONNECTION_ERROR||t1_==HTTPClient.STATUS_DISCONNECTED){
				failed=!T(sent)||code==0;
				closed=true;
			}
		}
		if(T(closed)&&code==0)code=(T(http.has_response())?http.get_response_code():((Var)0));
		while(true){
			Var end=text.find(10);
			if(end<0)break;
			lines.append(text.slice(0,end).get_string_from_utf8());
			text=text.slice(end+1);
		}
		if(T(closed)&&!T(text.is_empty())){
			lines.append(text.get_string_from_utf8());
			text.clear();
		}
		return lines;
	}

	public Var stop()
	{
		http.close();
		closed=true;
		return default;
	}
}
}
