#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public class GameUpdates : Node
{
	public static class State{public const long IDLE=0,CHECKING=IDLE+1,CURRENT=CHECKING+1,DOWNLOADING=CURRENT+1,VERIFYING=DOWNLOADING+1,READY=VERIFYING+1,FAILED=READY+1;}
	public static readonly Var RELEASES="https://github.com/Nivarro-boop/Tides-of-Fortune/releases/";
	public static readonly Var FEED=RELEASES+"latest/download/update.json";
	public static readonly Var INSTALLER="TidesOfFortune-Setup.exe";
	public const long LIMIT=536870912;
	public const long MAX_FEED=4096;
	public static readonly Var PREFIX="TidesOfFortune-Update-";
	public Var changed=new Signal("changed");
	public Var state;
	public Var status="Noch nicht geprüft.";
	public Var installed=false;
	public Var current;
	public Var candidate=D();
	public Var directory="";
	public Var staged="";
	public Var pending_file="";
	public Var request;
	public Var hash_job;
	public Var handed_off=false;

	public GameUpdates()
	{
		hooks|=Hook.process;
		state=GameUpdates.State.IDLE;
		current=ProjectSettings.get_setting("application/config/version");
	}
	public static GameUpdates New()=>new GameUpdates();

	public static Var version_code(Var value)
	{
		Var parts=value.split(".");
		if(parts.size()!=3)return toint(-1);
		Var code=0;
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var s=parts[i];
			Var maximum=(i==2?((Var)65535):((Var)255));
			if(s.length()>5||!T(s.is_valid_int())||s!=str(toint(s))||toint(s)<0||toint(s)>maximum)return toint(-1);
			code=code*(maximum+1)+toint(s);
		}
		return toint(code);
	}

	public static Var signed_message(Var info)
	{
		return ((Var)("TidesOfFortune/Windows-x64/v1\n%s\n%d\n%s\n"))%A(info.version,info.size_,info.sha256_);
	}

	public static Var details(Var body)=>details(body,GameUpdateKey.PEM);
	public static Var details(Var body,Var pem)
	{
		body=PackB(body);
		if(T(body.is_empty())||body.size()>MAX_FEED)return D();
		foreach(Var b in Iter(body)){
			if(b>127||b==0)return D();
		}
		Var parser=(Var)new JSON();
		if(parser.parse(body.get_string_from_ascii())!=K.OK)return D();
		Var data=parser.data;
		if(type_of(data)!=K.TYPE_DICTIONARY||data.size()!=4)return D();
		foreach(Var k in Iter(A("version","sha256","signature"))){
			if(type_of(data.get(k))!=K.TYPE_STRING)return D();
		}
		if(version_code(data.version)<0)return D();
		Var n=data.get("size");
		if(!In(type_of(n),A(K.TYPE_FLOAT,K.TYPE_INT))||!T(is_finite(n))||n<1||n>LIMIT||toint(n)!=n)return D();
		data.size_=toint(n);
		if(data.sha256_.length()!=64||!T(data.sha256_.is_valid_hex_number(false))||data.sha256_.to_lower()!=data.sha256_)return D();
		if(data.signature.length()!=512)return D();
		foreach(Var c in Iter(data.signature)){
			if(!In(c,"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"))return D();
		}
		Var public_key=(Var)new CryptoKey();
		if(public_key.load_from_string(pem,true)!=K.OK)return D();
		Var signature=Marshalls.base64_to_raw(data.signature);
		if(!T(((Var)new Crypto()).verify(HashingContext.HASH_SHA256,signed_message(data).sha256_buffer(),signature,public_key)))return D();
		return data;
	}

	public static Var package_url(Var version)
	{
		if(version_code(version)<0)return (Var)("");
		return RELEASES+"download/v"+version+"/"+INSTALLER;
	}

	public static Var matches(Var path,Var info)
	{
		if(T(path.is_empty())||T(info.is_empty())||!T(FileAccess.file_exists(path)))return tobool(false);
		Var f=FileAccess.open(path,FileAccess.READ);
		if(!T(f))return tobool(false);
		Var size=f.get_length();
		f.close();
		return tobool(size==info.size_&&FileAccess.get_sha256(path)==info.sha256_);
	}

	public Var configure(Var automatic)
	{
		automatic=tobool(automatic);
		set_process(false);
		Var app=OS.get_executable_path().get_base_dir();
		installed=T(OS.has_feature("windows"))&&!T(OS.has_feature("editor"))&&!T(OS.has_feature("dedicated_server"))&&T(FileAccess.file_exists(app.path_join("Installation.txt")));
		if(!T(installed)){
			status="Automatische Updates gibt es in der installierten Windows-Version.";
			return default;
		}
		directory=OS.get_environment("LOCALAPPDATA").path_join("TidesOfFortune/Updates");
		if(!T(directory.is_absolute_path()))directory=ProjectSettings.globalize_path("user://updates");
		_cleanup();
		if(T(automatic)&&!In("--no-update",OS.get_cmdline_user_args()))fn("check").call_deferred();
		else if(!T(automatic))status="Automatische Updates sind ausgeschaltet.";
		return default;
	}

	public Var _cleanup()
	{
		if(!T(DirAccess.dir_exists_absolute(directory)))return default;
		Var now=Time.get_unix_time_from_system();
		foreach(Var file in Iter(DirAccess.get_files_at(directory))){
			if(!T(file.begins_with(PREFIX))||!((T(file.ends_with(".exe"))||T(file.ends_with(".part")))))continue;
			Var path=directory.path_join(file);
			Var version=file.trim_prefix(PREFIX).get_slice("-",0);
			if(version_code(version)<0)continue;
			if(version_code(version)<=version_code(current)||now-FileAccess.get_modified_time(path)>86400.0)DirAccess.remove_absolute(path);
		}
		return default;
	}

	public Var _state(Var next,Var message)
	{
		state=next;
		status=message;
		changed.emit();
		return default;
	}

	public Var busy()
	{
		return tobool(In(state,A(GameUpdates.State.CHECKING,GameUpdates.State.DOWNLOADING,GameUpdates.State.VERIFYING)));
	}

	public Var description()
	{
		if(state==GameUpdates.State.DOWNLOADING&&T(is_instance_valid(request))){
			Var percent=clampi(toint(100.0*request.get_downloaded_bytes()/candidate.size_),0,100);
			return ((Var)("Version %s wird geladen  ·  %d %%"))%A(candidate.version,percent);
		}
		return status;
	}

	public Var check()
	{
		if(!T(installed)||T(busy())||state==GameUpdates.State.READY)return default;
		candidate=D();
		_state(GameUpdates.State.CHECKING,"Suche nach einer neuen Version …");
		_fetch(FEED);
		return default;
	}

	public virtual Var _fetch(Var url)
	{
		request=(Var)new HTTPRequest();
		add_child(request);
		request.use_threads=true;
		request.max_redirects=5;
		request.accept_gzip=false;
		request.timeout_=(state==GameUpdates.State.CHECKING?((Var)12.0):((Var)1200.0));
		request.body_size_limit=(state==GameUpdates.State.CHECKING?((Var)MAX_FEED):candidate.size_);
		if(state==GameUpdates.State.DOWNLOADING)request.download_file=pending_file;
		request.request_completed.connect(fn("_response"),K.CONNECT_ONE_SHOT);
		if(request.request(url,PackS(A("User-Agent: TidesOfFortune/"+current,"Cache-Control: no-cache")))!=K.OK){
			_failure("GitHub ist gerade nicht erreichbar. Du kannst offline weiterspielen.");
		}
		return default;
	}

	public Var _response(Var result,Var code,Var _headers,Var body)
	{
		result=toint(result);code=toint(code);_headers=PackS(_headers);body=PackB(body);
		_stop_request();
		if(result!=HTTPRequest.RESULT_SUCCESS||code!=200){
			_failure("Update nicht verfügbar. Prüfe deine Verbindung oder versuche es später erneut.");
			return default;
		}
		if(state==GameUpdates.State.CHECKING){
			candidate=details(body);
			if(T(candidate.is_empty())||version_code(current)<0){
				_failure("Die Update-Signatur oder die Versionsangabe ist ungültig.");
				return default;
			}
			if(version_code(candidate.version)<=version_code(current)){
				_state(GameUpdates.State.CURRENT,"Deine Version ist aktuell.");
				return default;
			}
			if(DirAccess.make_dir_recursive_absolute(directory)!=K.OK){
				_failure("Der Update-Ordner konnte nicht angelegt werden.");
				return default;
			}
			Var nonce=(((Var)new Crypto()).generate_random_bytes(12)).hex_encode();
			Var @base=directory.path_join(PREFIX+candidate.version+"-"+nonce);
			pending_file=@base+".part";
			staged=@base+".exe";
			_state(GameUpdates.State.DOWNLOADING,"Update wird geladen …");
			_fetch(package_url(candidate.version));
		}
		else if(state==GameUpdates.State.DOWNLOADING){
			_state(GameUpdates.State.VERIFYING,"Download wird geprüft …");
			// Hash on a worker so gameplay continues even on slow disks.
			Var path=pending_file;
			Var info=candidate.duplicate();
			hash_job=(Var)new Thread();
			if(hash_job.start(Lam(_q8=>matches(path,info)),Thread.PRIORITY_LOW)!=K.OK){
				_failure("Die Dateiprüfung konnte nicht gestartet werden.");
				return default;
			}
			set_process(true);
		}
		return default;
	}

	public override Var _process(Var _delta)
	{
		if(!T(hash_job)||T(hash_job.is_alive()))return default;
		Var ok=hash_job.wait_to_finish();
		hash_job=Nil;
		set_process(false);
		if(!T(ok)){
			_failure("Die heruntergeladene Datei ist unvollständig oder beschädigt.");
			return default;
		}
		if(DirAccess.rename_absolute(pending_file,staged)!=K.OK){
			_failure("Die Installation konnte nicht vorbereitet werden.");
			return default;
		}
		pending_file="";
		_state(GameUpdates.State.READY,((Var)("Version %s ist bereit. Sie wird beim Beenden installiert."))%candidate.version);
		return default;
	}

	public Var _stop_request()
	{
		if(T(is_instance_valid(request))){
			request.cancel_request();
			request.queue_free();
		}
		request=Nil;
		return default;
	}

	public Var _discard()
	{
		_stop_request();
		if(T(hash_job)&&T(hash_job.is_started()))hash_job.wait_to_finish();
		hash_job=Nil;
		set_process(false);
		foreach(Var file in Iter(A(pending_file,staged))){
			if(file!=""&&T(FileAccess.file_exists(file)))DirAccess.remove_absolute(file);
		}
		pending_file="";
		staged="";
		candidate=D();
		return default;
	}

	public Var cancel()
	{
		_discard();
		_state(GameUpdates.State.IDLE,"Automatische Updates sind ausgeschaltet.");
		return default;
	}

	public Var _failure(Var reason)
	{
		_discard();
		_state(GameUpdates.State.FAILED,reason);
		return default;
	}

	public Var install(Var restart)
	{
		restart=tobool(restart);
		if(state!=GameUpdates.State.READY||!T(installed)||T(handed_off))return tobool(false);
		// Revalidate bytes just before handing off to Windows, even after a long voyage.
		if(T(details(JSON.stringify(candidate).to_utf8_buffer()).is_empty())||version_code(candidate.version)<=version_code(current)||!T(matches(staged,candidate))){
			_failure("Das Update konnte nicht bestätigt werden. Bitte erneut prüfen.");
			return tobool(false);
		}
		Var args=PackS(A("--update",str(OS.get_process_id())));
		if(T(restart))args.append("--restart");
		handed_off=OS.create_process(staged,args)>0;
		if(!T(handed_off))_failure("Das Setup konnte nicht starten. Bitte erneut prüfen.");
		return tobool(handed_off);
	}

	public override Var _exit_tree()
	{
		if(!T(handed_off))_discard();
		return default;
	}
}
}
