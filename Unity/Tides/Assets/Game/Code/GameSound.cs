#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class GameSound : Node
{
	// Ogg streams are decoded on demand. A small fixed pool limits simultaneous effects.
	public static readonly Var TRACKS=A("morning","passage","starlight","corsairs");
	public static readonly Var BEDS=A("breakers","gale","shower","deep");
	public static readonly Var EFFECTS=A("tap","hover","back","loot","award","save","chat","pin","step","deck","splash","block","strike","blast","sink","slash","wood","hurt","heal","smoke","gull","thunder","sail");
	public static readonly Var TIME_GAPS=D("hover",0.08,"tap",0.06,"blast",0.14,"wood",0.085,"splash",0.19,"loot",0.27,"award",0.51,"strike",0.13);
	public Var music=A();
	public Var layers=A();
	public Var fx=A();
	public Var files=D();
	public Var active="";
	public Var next=0;
	public Var cursor=0;
	public Var last=D();
	public Var age=0.0;
	public Var foot=0.0;
	public Var gull=4.8;
	public Var roll=2.7;
	public Var combat=0.0;
	public Var old_sail=0;
	public Var options=D();
	public Var pools=A();
	public Var muted=false;
	public Var pause_song=0.0;
	public Var track_time=0.0;

	public GameSound()
	{
	}
	public static GameSound New()=>new GameSound();

	// Kurze, nasale Rufe. Harmonische einer fallenden Grundfrequenz durch zwei
	// Resonanzbereiche führen. Die drei Stimmen setzen beim Sprung nacheinander ein.
	public Var _quacks(Var voices)
	{
		voices=toint(voices);
		Var stream=(Var)new AudioStreamWAV();
		stream.format_=AudioStreamWAV.FORMAT_16_BITS;
		stream.mix_rate_=22050;
		Var pcm=PackB();
		Var count=roundi(stream.mix_rate_*(0.25+0.16*(voices-1)));
		pcm.resize(count*2);
		Var noise=(Var)new RandomNumberGenerator();
		noise.seed=1877;
		foreach(Var i in Iter(voices)){
			Var phase=0.0;
			Var start=roundi(i*0.16*stream.mix_rate_);
			Var pitch=A(248.0,315.0,373.0)[i];
			foreach(Var j in Iter(mini(count-start,roundi(0.245*stream.mix_rate_)))){
				Var t=tofloat(j)/stream.mix_rate_;
				Var env=smoothstep(0.0,0.019,t)*(1.0-smoothstep(0.085,0.236,t));
				Var f=pitch*(0.89+0.31*sin(PI*minf(1.0,t/0.171))-0.24*t/0.24);
				phase+=TAU*f/stream.mix_rate_*(1.0+noise.randf_range(-0.027,0.027));
				Var tone=0.24*sin(phase)+0.68*sin(phase*2.0)+0.54*sin(phase*3.0);
				tone+=0.44*sin(phase*4.0)+0.36*sin(phase*5.0)+0.21*sin(phase*7.0);
				Var pos=(start+j)*2;
				Var value=pcm.decode_s16(pos)+roundi(env*(tone+noise.randf_range(-0.139,0.139))*6040.0);
				pcm.encode_s16(pos,clampi(value,-32767,32767));
			}
		}
		stream.data=pcm;
		return stream;
	}

	public Var setup(Var config)
	{
		options=config;
		files["quack"]=_quacks(1);
		files["chorus"]=_quacks(3);
		foreach(Var code in Iter(TRACKS+BEDS+EFFECTS)){
			Var file=load("res://assets/audio/"+code+".ogg");
			file.loop=In(code,BEDS)||In(code,TRACKS);
			files[code]=file;
		}
		for(long _j=0,_je=2;_j<_je;_j++){
			Var j=_j;
			music.append(_player());
		}
		foreach(Var code2 in Iter(BEDS)){
			Var player=_player();
			player.stream=files[code2];
			layers.append(player);
		}
		for(long _i=0,_ie=16;_i<_ie;_i++){
			Var i=_i;
			fx.append(_player());
		}
		return default;
	}

	public Var _player()
	{
		Var p=(Var)new AudioStreamPlayer();
		add_child(p);
		p.volume_db=-65.0;
		return p;
	}

	// Stoppt alles und liefert schwache Verweise auf die Klänge, die der Mischer noch festhält.
	public Var finish()
	{
		muted=true;
		Var held=A();
		foreach(Var _p in Iter(music+layers+fx)){
			Var p=_p;
			if(T(is_instance_valid(p))){
				if(T(p.stream))held.append(weakref(p.stream));
				p.stop();
				p.stream=Nil;
			}
		}
		files.clear();
		return held;
	}

	public Var play(Var code)=>play(code,((Var)1.0));
	public Var play(Var code,Var volume)
	{
		volume=tofloat(volume);
		if(!In(code,files)||T(muted)||options.volume*options.effects<=0.001)return default;
		if(age<last.get(code,-12.0)+TIME_GAPS.get(code,0.033))return default;
		last[code]=age;
		Var p=fx[cursor%fx.size()];
		cursor+=1;
		p.stream=files[code];
		Var duck=D("hover",0.13,"tap",0.33,"loot",0.52,"award",0.75,"splash",0.35,"step",0.36,"deck",0.25,"gull",0.132,"blast",1.09,"sail",0.42).get(code,0.69);
		p.volume_db=linear_to_db(maxf(0.0001,volume*duck*options.effects*options.volume));
		p.pitch_scale=(!In(code,A("loot","award","chat","pin","save"))?randf_range(0.887,1.083):((Var)1.0));
		p.play();
		return default;
	}

	public Var _volume(Var p,Var v,Var dt)
	{
		v=tofloat(v);dt=tofloat(dt);
		if(T(muted))v=0.0;
		Var db=linear_to_db(maxf(0.00014,v));
		Var now=db_to_linear(p.volume_db);
		if(absf(now-v)>0.00017)p.volume_db=linear_to_db(maxf(0.00014,lerpf(now,v,1.0-exp(-dt))));
		if(v>0.0002&&!T(p.playing)&&p.stream!=Nil)p.play();
		else if(v<=0.0002&&now<0.00035&&T(p.playing))p.stop();
		return default;
	}

	public Var step(Var dt,Var app)
	{
		dt=tofloat(dt);
		age+=dt;
		Var wanted="morning";
		Var land=1.0;
		Var windy=0.15;
		Var rain=0.0;
		Var underwater=0.0;
		Var fighting=false;
		Var indoors=false;
		foot-=dt;
		roll-=dt;
		gull-=dt;
		combat-=dt;
		if(T(app.playing)&&T(app.net)&&T(app.net.linked)&&!T(app.net.view_.is_empty())){
			Var net=app.net;
			Var v=net.view_;
			Var me=v.me_;
			if(me.state_==6)underwater=1.0;
			if(In(v.weather,A(2,3))){
				rain=(v.weather==3?((Var)1.0):((Var)0.6));
				if(roll<=0.0&&v.weather==3){
					roll=randf_range(7.5,23.0);
					play("thunder",0.76);
				}
			}
			if(v.port<0)land=0.22;
			indoors=me.y<(-20.0)&&me.deck==0;
			if(In(me.deck,v.ships)){
				Var ship=v.ships[me.deck];
				windy=clampf(0.18+absf(ship.speed)*0.041+(v.weather==3?((Var)0.38):((Var)0.0)),0.18,1.0);
				if(old_sail!=ship.sail_)play("sail",0.57);
				old_sail=ship.sail_;
			}
			if(!T(net.paused)){
				foreach(Var item in Iter(net.effects)){
					Var dist=item[1].distance_to(me.p);
					if(dist>95)continue;
					if(In(item[0],A("wood","hurt","blast","strike"))&&dist<36&&!T(v.safe_))combat=12.0;
					Var kind=(item[0]=="treasure"?((Var)"loot"):(item[0]=="level"?((Var)"award"):item[0]));
					if(kind=="northstar")play("blast",0.44/(1+dist*0.066));
					else if(kind=="slam"){
						play("splash",2.4*item[2]/(1+dist*0.066));
						play("deck",1.6*item[2]/(1+dist*0.066));
					}
					else if(kind=="scrape")play((item[3]>0?((Var)"wood"):((Var)"step")),(item[3]>0?((Var)0.3):((Var)1.3))/(1+dist*0.066));
					else {play(kind,maxf(0.05,1.0/(1+dist*0.066)));}
				}
				if(foot<=0.0&&In(me.state_,A(1,2,5,6))&&me.v.length()>0.91){
					foot=(me.state_==2?((Var)0.246):(me.state_>4?((Var)0.694):((Var)0.374)));
					play((me.state_>4?((Var)"splash"):(me.deck!=0||v.port>=0?((Var)"deck"):((Var)"step"))),(me.state_>4?((Var)0.31):(T(indoors)?((Var)1.1):((Var)0.85))));
				}
			}
			fighting=combat>0&&!T(v.safe_);
			wanted=(T(fighting)?((Var)"corsairs"):(v.clock<367||v.clock>1116||T(underwater)?((Var)"starlight"):((Var)"passage")));
			if(T(net.paused))land*=0.35;
		}
		if(gull<=0.0&&!T(indoors)&&rain<=0&&underwater<=0&&land>0.6){
			play("gull");
			gull=randf_range(17.0,41.0);
		}
		if(wanted!=active){
			active=wanted;
			next=1-next;
			music[next].stop();
			{Var t1_=music[next];t1_.stream=files[wanted];}
			{Var t2_=music[next];t2_.volume_db=-70.0;}
			track_time=0.0;
			pause_song=0.0;
		}
		track_time+=dt;
		pause_song-=dt;
		if(!T(fighting)&&T(app.playing)&&track_time>files[wanted].get_length()-1.6){
			pause_song=randf_range(34,65);
			track_time=-pause_song;
		}
		Var master=options.volume;
		Var gain=options.music*master*(T(app.playing)?((Var)0.39):((Var)0.55))*(T(underwater)?((Var)0.58):((Var)1.0));
		// Wer der Crew etwas zuruft, soll nicht gegen die Musik anreden.
		if(app.O_ is GameClient g&&g.crew_ears!=null&&g.crew_ears.down)gain*=0.2;
		// Im Schankraum spielt die eigene Kapelle. Draußen bleibt nur ein Rest von Wind, Regen und Brandung.
		if(T(indoors))gain=0.0;
		if(T(app.stage)&&T(app.stage.room)&&T(app.stage.room.tune)){
			if(T(app.stage.room.crowd)){{Var t4_=app.stage.room.crowd;t4_.volume_db=linear_to_db(maxf(0.0001,master*options.get("effects",1.0)*(T(muted)?((Var)0.0):((Var)1.0))));}}
			{Var t3_=app.stage.room.tune;t3_.volume_db=linear_to_db(maxf(0.0001,master*(0.25+0.75*options.music)*0.95*(T(muted)?((Var)0.0):((Var)1.0))*(T(app.front_.is_open())&&app.front_.page=="talk"?((Var)0.42):((Var)1.0))));}
		}
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			_volume(music[i],(i==next&&pause_song<=0?gain:((Var)0.0)),dt*1.6);
		}
		Var levels=A((0.18+land*0.08)*options.get("waves",0.5)*(1-underwater),windy*(1-underwater)*0.43,rain*(1-underwater)*0.62,underwater*0.36);
		foreach(Var i2 in Iter(layers.size()))_volume(layers[i2],levels[i2]*options.ambience*master*(T(indoors)?((Var)0.12):((Var)1.0)),dt*2.7);
		return default;
	}
}
}
