#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class NetVault : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const long VERSION=3;
	// Größe der Inseln im Spielstand: fehlt (vor 1.6), 2 (erste 1.6) oder 3 (große Inseln).
	public const long ISLE_SIZE=4;
	// Ein Spielstand gehört immer nur einem laufenden Spiel. Das Lebenszeichen wird mit jedem Speichern erneuert.
	public const double HEARTBEAT=50.0;
	public Var slot="";
	public Var path="";
	public Var source="";
	public Var last_error="";
	public Var key;
	public Var writes=0;
	public Var held=false;
	// Der offene Dateigriff schützt auch bei pausiertem Spiel und nach Standby.
	// Eine alte, liegengebliebene Markierung sperrt dagegen niemanden dauerhaft.
	System.IO.FileStream lease;

	void Stamp()
	{
		var bytes=System.Text.Encoding.ASCII.GetBytes((((Var)("%d %d"))%A(OS.get_process_id(),toint(Time.get_unix_time_from_system()))).Str);
		lease.Position=0;
		lease.Write(bytes,0,bytes.Length);
		lease.SetLength(bytes.Length);
		lease.Flush();
	}

	public NetVault()
	{
	}
	public static NetVault New(Var p0){var o=new NetVault();o._init(p0);return o;}

	public Var _init(Var folder)
	{
		slot=folder.validate_filename();
		path="user://saves/"+slot+".tide";
		DirAccess.make_dir_recursive_absolute("user://saves");
		return default;
	}

	public Var identity()
	{
		if(key!=Nil)return key;
		Var filename="user://saves/"+slot+".key";
		// Eine leere Datei stammt von einem abgebrochenen ersten Start und enthält kein Profil.
		if(T(FileAccess.file_exists(filename))&&!T(FileAccess.get_file_as_bytes(filename).is_empty())){
			key=(Var)new CryptoKey();
			if(key.load(filename)==K.OK)return key;
			key=Nil;
			last_error="Profil-Schlüssel nicht lesbar: "+ProjectSettings.globalize_path(filename);
			return Nil;
		}
		key=((Var)new Crypto()).generate_rsa(2048);
		Var fresh=filename+".writing";
		if(key==Nil||key.save(fresh)!=K.OK||DirAccess.rename_absolute(fresh,filename)!=K.OK){
			last_error="Profil-Schlüssel konnte nicht gespeichert werden.";
			key=Nil;
		}
		return key;
	}

	public Var occupied()
	{
		Var mark=path+".lock";
		if(T(held)||!T(FileAccess.file_exists(mark)))return tobool(false);
		Var text=FileAccess.get_file_as_string(mark).split(" ");
		if(text.size()!=2)return tobool(false);
		Var owner=toint(text[0]);
		return tobool(owner!=OS.get_process_id()&&Time.get_unix_time_from_system()-tofloat(text[1])<HEARTBEAT&&T(OS.is_process_running(owner)));
	}

	public Var hold()
	{
		if(lease!=null)return true;
		last_error="";
		try{
			if(!T(occupied())){
				lease=new System.IO.FileStream(Files.Real(path.Str+".lock"),System.IO.FileMode.OpenOrCreate,System.IO.FileAccess.ReadWrite,System.IO.FileShare.Read);
				Stamp();
				held=true;
				return true;
			}
		}
		catch(System.Exception e) when(e is System.IO.IOException || e is System.UnauthorizedAccessException){
			release();
			if(e is System.UnauthorizedAccessException||((e.HResult&65535)!=32&&(e.HResult&65535)!=33)){
				last_error="Der Speicherordner ist nicht beschreibbar. Prüfe den freien Platz und die Zugriffsrechte.";
				return false;
			}
		}
		last_error="Diese Reise läuft gerade in einem anderen Spielfenster.";
		return false;
	}

	public Var release()
	{
		if(lease!=null){
			try{lease.Dispose();}catch(System.IO.IOException){}
			lease=null;
			DirAccess.remove_absolute(path+".lock");
		}
		held=false;
		return default;
	}

	public Var read_file(Var filename)
	{
		if(!T(FileAccess.file_exists(filename)))return D();
		Var file=FileAccess.open(filename,FileAccess.READ);
		if(file==Nil)return D();
		try{return ReadData(file);}
		catch(System.Exception e) when(e is System.IO.IOException || e is System.ArgumentException || e is System.OverflowException || e is System.IndexOutOfRangeException){return D();}
		finally{file.close();}
	}

	Var ReadData(Var file)
	{
		if(file.get_length()<40||file.get_length()>64000000)return D();
		Var signature=file.get_buffer(32);
		Var size=file.get_32();
		if(size<=0||size>96000000)return D();
		Var bytes=file.get_buffer(file.get_length()-36);
		Var ctx=(Var)new HashingContext();
		ctx.start(HashingContext.HASH_SHA256);
		ctx.update(bytes);
		if(ctx.finish()!=signature)return D();
		Var expanded=bytes.decompress(size,FileAccess.COMPRESSION_ZSTD);
		if(expanded.size()!=size)return D();
		Var safedata=bytes_to_var(expanded);
		if(type_of(safedata)!=K.TYPE_DICTIONARY||safedata.get("version")!=VERSION)return D();
		foreach(Var k in Iter(A("profiles","clock","age","seed","goods","guilds"))){
			if(!T(safedata.has(k)))return D();
		}
		foreach(Var k2 in Iter(A("profiles","goods","guilds"))){
			if(type_of(safedata[k2])!=K.TYPE_DICTIONARY)return D();
		}
		foreach(Var k3 in Iter(A("age","clock","seed"))){
			if(!In(type_of(safedata[k3]),A(K.TYPE_INT,K.TYPE_FLOAT))||!T(is_finite(tofloat(safedata[k3]))))return D();
		}
		Var scale=safedata.get("sea_scale",1.0);
		Var sizeVersion=safedata.get("isle_size",1);
		if(!In(type_of(scale),A(K.TYPE_INT,K.TYPE_FLOAT))||!T(is_finite(scale))||scale<=0)return D();
		if(type_of(sizeVersion)!=K.TYPE_INT||sizeVersion<1||sizeVersion>ISLE_SIZE)return D();
		foreach(Var d in Iter(safedata.profiles.values())){
			if(type_of(d)!=K.TYPE_DICTIONARY)return D();
			foreach(Var k4 in Iter(A("name","gold","xp","bag","hold","hull","gear","quest","home"))){
				if(!T(d.has(k4)))return D();
			}
			if(type_of(d.bag)!=K.TYPE_ARRAY||type_of(d.hold_)!=K.TYPE_ARRAY||type_of(d.quest)!=K.TYPE_DICTIONARY)return D();
			if(type_of(d.name_)!=K.TYPE_STRING||type_of(d.gold)!=K.TYPE_INT||type_of(d.xp)!=K.TYPE_INT)return D();
			if(type_of(d.home)!=K.TYPE_INT||d.home<0||d.home>=841)return D();
			if(!T(d.quest.is_empty())){
				Var kind=d.quest.get("type",-1);
				Var dst=d.quest.get("target",-1);
				if(type_of(kind)!=K.TYPE_INT||kind<0||kind>6||type_of(dst)!=K.TYPE_INT||dst<0||dst>=841)return D();
				if(kind==6){
					Var cargo=d.quest.get("item",-1);
					if(type_of(cargo)!=K.TYPE_INT||cargo<0||cargo>=SimBook.GOODS.size())return D();
				}
			}
			if(type_of(d.hull_)!=K.TYPE_INT||d.hull_<0||d.hull_>=SimBook.HULLS.size())return D();
			if(T(d.has("voyage"))&&(type_of(d.voyage)!=K.TYPE_ARRAY||d.voyage.size()<8))return D();
		}
		return safedata;
	}

	public Var read()
	{
		last_error="";
		source="";
		Var exists=false;
		foreach(Var filename in Iter(A(path,path+".bak",path+".writing"))){
			if(!T(FileAccess.file_exists(filename)))continue;
			exists=true;
			Var data=read_file(filename);
			if(T(data.is_empty()))continue;
			source=filename;
			if(filename!=path)last_error=filename==path+".writing"?"Unterbrochene Speicherung wiederhergestellt.":"Letzte Sicherung geladen.";
			return data;
		}
		if(T(exists))last_error="Speicherstand beschädigt. Die Dateien bleiben erhalten.";
		return D();
	}

	public Var restore(Var sea,Var data)
	{
		if(T(data.is_empty()))return default;
		sea.clock=data.clock;
		sea.age=data.age;
		sea.profiles=data.profiles;
		// Meer und Inseln sind mehrmals gewachsen. Wer gespeichert hat, rückt mit der nächsten Küste mit.
		double ratio=SimBook.SCALE_SEA/data.get("sea_scale",1.0).R;
		Var isle_size=toint(data.get("isle_size",1));
		if(System.Math.Abs(ratio-1)>0.0001||isle_size<ISLE_SIZE){
			foreach(Var profile in Iter(sea.profiles.values())){
				if(!T(profile.has("voyage")))continue;
				Var v=profile.voyage;
				foreach(Var i in Iter(A(0,3))){
					Var p=carried(sea.world,Vec2(v[i],v[i+1]),ratio,isle_size);
					v[i]=p.x;
					v[i+1]=p.y;
				}
			}
		}
		sea.goods=data.goods;
		sea.guilds=data.guilds;
		sea.wind=data.get("wind",0.0);
		sea.target_wind=sea.wind;
		sea.weather=data.get("weather",0);
		sea.next_event=sea.age+90.0;
		sea.next_weather=sea.age+130.0;
		sea.market_time=sea.age+28.0;
		return default;
	}

	/// <summary>Wohin eine gespeicherte Stelle gehört. ratio: Meer jetzt geteilt durch Meer damals. isle_size: Inselgröße damals.</summary>
	public static Var carried(Var world,Var old,double ratio,Var isle_size)
	{
		string before=isle_size<ISLE_SIZE?"r"+(toint(isle_size)-1).Str:"r";
		Var home=Nil;
		double best=60;
		foreach(Var a in Iter(world.islands)){
			double gap=old.distance_to(a.p/ratio).R-a[before].R;
			if(gap<best){
				best=gap;
				home=a;
			}
		}
		if(home!=Nil){
			double was=home[before].R,now=home.r.R;
			Var away=old-home.p/ratio;
			double far=away.length().R;
			// Am Steg bleibt der Liegeplatz genau gleich: Der Steg ist nur weiter hinausgerückt.
			if(home.kind==0&&far>=was&&away.y>0&&absf(away.x)<14.0)return home.p+away+Vec2(0,now-was);
			return home.p+away.normalized()*(far<was?far*now/was:far+now-was);
		}
		// Auf offener See: Liegt dort inzwischen eine Küste, dann knapp davor.
		Var p=old*ratio;
		foreach(Var a in Iter(world.islands)){
			if(p.distance_to(a.p)<a.r+46.0)return a.p+a.p.direction_to(p)*(a.r+46.0);
		}
		return p;
	}

	public Var save(Var sea)
	{
		bool temporary=lease==null;
		if(temporary&&!T(hold()))return false;
		try{
			return WriteData(sea);
		}
		catch(System.Exception e) when(e is System.IO.IOException || e is System.UnauthorizedAccessException){
			return false;
		}
		finally{if(temporary)release();}
	}

	Var WriteData(Var sea)
	{
		foreach(Var u in Iter(sea.players.values()))sea.save_player(u);
		Var data=D("sea_scale",sea.B.SCALE_SEA,"isle_size",ISLE_SIZE,"version",VERSION,"seed",sea.world.world_seed,"clock",sea.clock,"age",sea.age,"profiles",sea.profiles,"guilds",sea.guilds,"goods",sea.goods,"wind",sea.wind,"weather",sea.weather);
		Var bytes=var_to_bytes(data);
		Var payload=bytes.compress(FileAccess.COMPRESSION_ZSTD);
		Var ctx=(Var)new HashingContext();
		ctx.start(HashingContext.HASH_SHA256);
		ctx.update(payload);
		Var tmp=path+".writing";
		// Nach einem Absturz kann die einzige lesbare Generation noch .writing heißen.
		if(T(FileAccess.file_exists(tmp))&&T(read_file(path).is_empty())&&T(read_file(path+".bak").is_empty())&&!T(read_file(tmp).is_empty())){
			if(DirAccess.rename_absolute(tmp,path)!=K.OK)return false;
		}
		Var file=FileAccess.open(tmp,FileAccess.WRITE);
		if(file==Nil)return false;
		try{
			file.store_buffer(ctx.finish());
			file.store_32(bytes.size());
			file.store_buffer(payload);
			file.flush();
		}
		finally{file.close();}
		if(file.get_error()!=K.OK||T(read_file(tmp).is_empty()))return false;
		// Unter Windows ersetzt File.Replace das Original und legt die vorige Generation
		// in einem Schritt ab. Ist das Original defekt, bleibt eine gute .bak erhalten.
		string target=Files.Real(path.Str),pending=Files.Real(tmp.Str);
		if(System.IO.File.Exists(target)){
			bool healthy=!T(read_file(path).is_empty());
			System.IO.File.Replace(pending,target,healthy?target+".bak":null);
		}
		else System.IO.File.Move(pending,target);
		reports(sea);
		Stamp();
		writes+=1;
		return tobool(true);
	}

	public Var reports(Var sea)
	{
		if(T(sea.complaints.is_empty()))return default;
		Var log_path="user://saves/"+slot+"-reports.jsonl";
		Var f=FileAccess.open(log_path,(T(FileAccess.file_exists(log_path))?((Var)FileAccess.READ_WRITE):((Var)FileAccess.WRITE)));
		if(f==Nil)return default;
		f.seek_end();
		foreach(Var entry in Iter(sea.complaints))f.store_line(JSON.stringify(entry));
		f.close();
		sea.complaints.clear();
		return default;
	}
}
}
