#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestUpdates : SceneTree
{
	public static Var Updates=>script(typeof(GameUpdates));
	public Var failures=A();
	public Var checks=0;

	public TestUpdates()
	{
	}
	public static TestUpdates New()=>new TestUpdates();

	public Var verify(Var ok,Var label)
	{
		ok=tobool(ok);
		checks+=1;
		if(!T(ok)){
			failures.append(label);
			print("FAIL ",label);
		}
		return default;
	}

	public override Var _initialize()
	{
		fn("run").call_deferred();
		return default;
	}

	public Var simulate(Var data,Var bytes,Var folder,Var source)=>Co.Run(simulate_co(data,bytes,folder,source));
	async System.Threading.Tasks.Task<Var> simulate_co(Var data,Var bytes,Var folder,Var source)
	{
		bytes=PackB(bytes);
		Var up=(Var)TestUpdates_Simulated.New();
		root.add_child(up);
		up.installed=true;
		up.directory=folder;
		up.current=data.version;
		up.check();
		up.check();
		verify(up.requests==A(GameUpdates.FEED),"Nur eine gleichzeitige Anfrage");
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),bytes);
		verify(up.state_==GameUpdates.State.CURRENT&&up.requests.size()==1,"Gleiche Version bleibt installiert");
		up.current="255.255.65535";
		up.check();
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),bytes);
		verify(up.state_==GameUpdates.State.CURRENT&&up.requests.size()==2,"Kein Downgrade");
		up.current="0.0.0";
		up.check();
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),bytes);
		verify(up.state_==GameUpdates.State.DOWNLOADING&&up.requests.back()==GameUpdates.package_url(data.version),"Download an signierte Version gebunden");
		if(up.state_!=GameUpdates.State.DOWNLOADING){
			up.free();
			return default;
		}
		Var f=FileAccess.open(up.pending_file,FileAccess.WRITE);
		f.store_string("incomplete");
		f.close();
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),A());
		while(T(up.busy()))await Co.Wait(process_frame);
		verify(up.state_==GameUpdates.State.FAILED&&T(DirAccess.get_files_at(folder).is_empty()),"Teildatei verworfen");
		up.check();
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),bytes);
		up.cancel();
		verify(up.state_==GameUpdates.State.IDLE&&up.staged==""&&up.pending_file=="","Abbrechen entfernt den Auftrag");
		up.check();
		up._response(HTTPRequest.RESULT_TIMEOUT,0,A(),A());
		verify(up.state_==GameUpdates.State.FAILED,"Zeitüberschreitung ohne blockierenden Dialog");
		up.check();
		up._response(HTTPRequest.RESULT_SUCCESS,404,A(),A());
		verify(up.state_==GameUpdates.State.FAILED,"Fehlendes Release");
		up.check();
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),bytes);
		Var path=source.path_join(GameUpdates.INSTALLER);
		verify(DirAccess.copy_absolute(path,up.pending_file)==K.OK,"Installationsdatei für Test bereitgestellt");
		up._response(HTTPRequest.RESULT_SUCCESS,200,A(),A());
		while(T(up.busy()))await Co.Wait(process_frame);
		verify(up.state_==GameUpdates.State.READY&&T(GameUpdates.matches(up.staged,data)),"Gültiges Paket bereit");
		if(up.state_==GameUpdates.State.READY){
			// Change a byte, preserving the length. Never invoke a setup from this offline check.
			f=FileAccess.open(up.staged,FileAccess.READ_WRITE);
			Var b=f.get_8();
			f.seek(0);
			f.store_8(b^1);
			f.close();
			verify(!T(GameUpdates.matches(up.staged,data)),"Verändertes Paket erkannt");
			verify(!T(up.install(false))&&up.state_==GameUpdates.State.FAILED,"Geänderte Datei beim Beenden abgewiesen");
		}
		up.free();
		return default;
	}

	public Var run()=>Co.Run(run_co());
	async System.Threading.Tasks.Task<Var> run_co()
	{
		Var opt=NetServer.arguments();
		Var folder=ProjectSettings.globalize_path("user://update-qa-"+str(OS.get_process_id()));
		DirAccess.make_dir_recursive_absolute(folder);
		foreach(Var v in Iter(A("","1.2","1.2.3.4","1.2.3-beta","-1.0.0","1.-1.0","01.4.0","1.0.+2","..","1.2.3/abc","1.2.3\n","256.0.0","0.256.0","1.2.65536"))){
			verify(GameUpdates.version_code(v)<0&&GameUpdates.package_url(v)=="","Versionsgrenze "+v);
		}
		verify(GameUpdates.version_code("1.10.0")>GameUpdates.version_code("1.9.65535"),"Numerischer Versionsvergleich");
		verify(GameUpdates.version_code("2.0.0")>GameUpdates.version_code("1.255.65535"),"Hauptversion");
		Var crypto=(Var)new Crypto();
		Var key=crypto.generate_rsa(3072);
		Var pem=key.save_to_string(true);
		Var data=D("version","1.10.2","size",8,"sha256",((Var)"Treasure").sha256_text());
		Var digest=GameUpdates.signed_message(data).sha256_buffer();
		data.signature=Marshalls.raw_to_base64(crypto.sign(HashingContext.HASH_SHA256,digest,key));
		Var text=JSON.stringify(data).to_utf8_buffer();
		verify(GameUpdates.details(text,pem)==data,"Signierte Daten lesbar");
		verify(GameUpdates.details(text).is_empty(),"Fremden Schlüssel abweisen");
		foreach(Var k in Iter(A("size","version","sha256","signature","url"))){
			Var other=data.duplicate();
			other[k]=D("size",7,"version","3.1.0","sha256",((Var)"treasure").sha256_text(),"signature",((Var)"A").repeat(512),"url","https://example.org")[k];
			verify(GameUpdates.details(JSON.stringify(other).to_utf8_buffer(),pem).is_empty(),"Änderung erkannt "+k);
		}
		foreach(Var junk in Iter(A("{}","false","[]","<html>",((Var)"x").repeat(4097)))){
			verify(GameUpdates.details(junk.to_utf8_buffer(),pem).is_empty(),"Ungültige Daten verworfen");
		}
		Var dummy=(Var)TestUpdates_Simulated.New();
		root.add_child(dummy);
		dummy.configure(true);
		dummy.check();
		verify(!T(dummy.installed)&&T(dummy.requests.is_empty()),"Editor sendet keine Anfrage");
		dummy.free();
		if(T(opt.has("release"))){
			Var bytes=FileAccess.get_file_as_bytes(opt.release_.path_join("update.json"));
			Var info=GameUpdates.details(bytes);
			verify(!T(info.is_empty()),"Freigabe mit Produktionsschlüssel");
			if(!T(info.is_empty())){
				verify(info.version==ProjectSettings.get_setting("application/config/version"),"Version des Installers");
				verify(GameUpdates.matches(opt.release_.path_join(GameUpdates.INSTALLER),info),"Größe und SHA-256 der EXE");
				await Co.Wait(simulate(info,bytes,folder,opt.release_));
			}
		}
		if(T(opt.has("live"))){
			Var up=(Var)GameUpdates.New();
			root.add_child(up);
			up.installed=true;
			up.directory=folder;
			up.current="0.0.0";
			up.check();
			while(T(up.busy()))await Co.Wait(process_frame);
			print("GitHub: ",up.status_);
			verify(up.state_==GameUpdates.State.READY&&up.candidate.version==ProjectSettings.get_setting("application/config/version"),"Anonyme Prüfung und Download");
			up.free();
		}
		verify(DirAccess.remove_absolute(folder)==K.OK,"Keine Testdateien übrig");
		print(((Var)("UPDATES %s checks=%d errors=%s"))%A((T(failures.is_empty())?((Var)"PASS"):((Var)"FAIL")),checks,str(failures)));
		quit(failures.size());
		return default;
	}
}

public sealed class TestUpdates_Simulated : GameUpdates
{
	public Var requests=A();

	public TestUpdates_Simulated()
	{
	}
	public static new TestUpdates_Simulated New()=>new TestUpdates_Simulated();

	public override Var _fetch(Var url)
	{
		requests.append(url);
		return default;
	}
}
}
