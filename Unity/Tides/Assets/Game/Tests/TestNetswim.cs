#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Schwimm- und Tauchanimation eines entfernten Spielers über das Netz (Fenstertest). Dedizierter Server und zwei Clients im selben Prozess, verbunden über einen UDP-Störproxy mit 100 ms Verzögerung je Richtung und 2 % Verlust. Client 1 schwimmt, taucht und hält an; Client 2 zeichnet ihn mit der echten Bühne (Snapshots 20 Hz). Geprüft: Schwimm- statt Tretpose bei Fahrt, gleichmäßiger Armzug, Wassertreten nach dem Halt, Kopf voran beim Abtauchen, keine Sprünge der Figur. Bilder: .work/net_swim_*.png</summary>
public sealed class TestNetswim : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(2,2,1,1,3,3,1,1);
	public Var proxy;
	public Var server;
	public Var c;
	public Var stage;
	public Var t=0.0;
	public Var start=-1.0;
	public Var phase="";
	public Var spot;
	public Var heading=0.0;
	public Var fails=0;
	public Var slot="";
	public Var samples=A();
	public Var shots;
	public Var taking=false;
	public Var done=false;

	public TestNetswim()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		proxy=(Var)TestNetSail_Proxy.New();
		server=(Var)NetChannel.New();
		c=A((Var)NetChannel.New(),(Var)NetChannel.New());
		spot=Vector2.ZERO;
		shots=D("crawl",false,"dive",false);
	}
	public static TestNetswim New()=>new TestNetswim();

	public Var check(Var name,Var ok)=>check(name,ok,((Var)""));
	public Var check(Var name,Var ok,Var info)
	{
		ok=tobool(ok);
		print((T(ok)?((Var)("PASS  ")):((Var)("FAIL  ")))+name+"   "+str(info));
		if(!T(ok))fails+=1;
		return default;
	}

	public override Var _initialize()
	{
		Var port=28260;
		slot="netqa-swim-"+str(Time.get_ticks_usec());
		if(!T(server.serve(D("port",port,"password","","slot",slot,"listed",false,"bind","127.0.0.1","pvp",false,"seed",1877)))){
			print("FAIL Server: ",server.error_);
			quit(1);
			return default;
		}
		if(!T(proxy.start(port+5,port,0.1,0.02))){
			print("FAIL Proxy");
			quit(1);
			return default;
		}
		c[0].connect_game("127.0.0.1",port+5,"","QA Schwimmer",LOOK,"qa-swim-1");
		c[1].connect_game("127.0.0.1",port+5,"","QA Beobachter",LOOK,"qa-swim-2");
		return default;
	}

	public Var swimmer()
	{
		return server.sea.players.get(c[0].who,D());
	}

	public Var watcher()
	{
		return server.sea.players.get(c[1].who,D());
	}

	public Var _put(Var u,Var p)
	{
		if(u.deck!=0)server.sea.leave_deck(u);
		u.p=p;
		u.y=SimSea.FLOAT;
		u.v=Vector2.ZERO;
		u.vy=0.0;
		u.wet=true;
		u.on_floor=false;
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		dt=tofloat(dt);
		t+=dt;
		proxy.poll(t);
		server.update(dt);
		proxy.poll(t);
		foreach(Var ch in Iter(c)){
			if(ch.role==NetChannel.CLIENT)ch.update(dt);
		}
		if(start<0.0){
			if(T(c[0].linked)&&T(c[1].linked)&&!T(swimmer().is_empty())&&!T(watcher().is_empty())&&T(((c[1].view_).players).has(c[0].who))){
				Var dock=server.sea.world.dock((swimmer().d).home);
				for(long _r=30,_re=260;_r<_re;_r+=6){
					Var r=_r;
					for(long _j=0,_je=24;_j<_je;_j++){
						Var j=_j;
						Var dir=Vector2.UP.rotated(TAU*j/24.0);
						Var p=dock+dir*r;
						Var ok=true;
						for(long _k=0,_ke=7;_k<_ke;_k++){
							Var k=_k;
							Var q=p+dir.orthogonal()*(k-3)*6.0;
							if(server.sea.world.floor_y(q)>(-5.5)||server.sea.world.ground(q)>(-0.6))ok=false;
						}
						if(T(ok)){
							spot=p;
							heading=SimBook.heading(dir.orthogonal());
							break;
						}
					}
					if(spot!=Vector2.ZERO)break;
				}
				_put(swimmer(),spot-SimBook.fwd(heading)*10.0);
				_put(watcher(),spot+SimBook.fwd(heading+PI/2)*9.0);
				start=t;
			}
			return tobool(false);
		}
		Var s=t-start;
		Var dir2=Vector2.ZERO;
		Var mask=0;
		if(s<3.0)phase="treten";
		else if(s<10.0){
			phase="kraulen";
			dir2=SimBook.fwd(heading);
		}
		else if(s<14.0)phase="halt";
		else if(s<17.0){
			phase="tauchen";
			dir2=SimBook.fwd(heading+PI);
			mask=SimSea.DIVE;
		}
		else if(s<21.0){
			phase="auftauchen";
			dir2=SimBook.fwd(heading+PI)*0.6;
			mask=SimSea.RISE;
		}
		else {phase="ende";}
		c[0].input(dir2,(dir2!=Vector2.ZERO?SimBook.heading(dir2):((Var)0.0)),mask);
		c[1].input(Vector2.ZERO,0.0,0);
		return tobool(false);
	}

	public override Var _process(Var dt)
	{
		dt=tofloat(dt);
		if(start<0.0||T(done))return tobool(false);
		if(stage==Nil){
			stage=(Var)WorldStage.New();
			root.add_child(stage);
			stage.setup((Var)ArtStudio.New(),c[1].world,D("quality",2,"reflections",true,"shadows",true,"follow",false,"shake",0.4,"sensitivity",1.0,"ego",false,"fov",55));
		}
		Var view=c[1].view_;
		if(T(view.players.has(c[0].who))){
			Var other=view.players[c[0].who];
			{Var t1_=stage.camera;t1_.desired_yaw=SimBook.heading(other.p-view.me_.p);}
			{Var t2_=stage.camera;t2_.zoom=0.5;}
			{Var t3_=stage.camera;t3_.manual=2.0;}
		}
		stage.drive(dt,c[1],false);
		(c[1].effects).clear();
		(c[1].messages).clear();
		Var item=stage.actors.sailors.get(c[0].who,D());
		if(!T(item.is_empty())&&phase!="ende"){
			Var n=item.node_;
			samples.append(A(t-start,phase,item.get("flow",Vector2.ZERO),n.paddle,n.stroke,n.swim_pitch,n.global_position,dt,view.players[c[0].who].state_));
		}
		if(phase=="kraulen"&&t-start>7.5&&!T(shots.crawl)&&!T(taking))_shot("crawl");
		if(phase=="tauchen"&&t-start>15.6&&!T(shots.dive)&&!T(taking))_shot("dive");
		if(phase=="ende"&&!T(taking)){
			done=true;
			_report();
		}
		return tobool(false);
	}

	public Var _shot(Var name)=>Co.Run(_shot_co(name));
	async System.Threading.Tasks.Task<Var> _shot_co(Var name)
	{
		taking=true;
		shots[name]=true;
		await Co.Wait(RenderingServer.frame_post_draw);
		root.get_texture().get_image().save_png("res://.work/net_swim_"+name+".png");
		print("BILD .work/net_swim_"+name+".png");
		taking=false;
		return default;
	}

	public Var _report()
	{
		Var swim=A();
		Var stop=A();
		Var pitch_min=INF;
		Var back=0;
		Var jumps=0;
		Var speeds=A();
		Var last_stroke=NAN;
		foreach(Var i in Iter(samples.size())){
			Var f=samples[i];
			// Bilder nach einem Bildschirmfoto (Halt > 50 ms) zählen nicht für Tempo und Sprünge.
			Var steady=i>0&&f[7]>0.0&&f[7]<0.05;
			if(f[1]=="kraulen"&&f[0]>5.0){
				swim.append(f);
				if(!T(is_nan(last_stroke))&&f[4]<last_stroke-0.0001)back+=1;
				last_stroke=f[4];
				if(T(steady)){
					Var a=samples[i-1][6];
					speeds.append(Vec2(f[6].x-a.x,f[6].z-a.z).length()/f[7]);
				}
			}
			if(f[1]=="halt"&&f[0]>13.0)stop.append(f);
			if(f[1]=="tauchen"&&f[8]==6)pitch_min=minf(pitch_min,f[5]);
			if(T(steady)&&f[6].distance_to(samples[i-1][6])>0.3){
				jumps+=1;
				print(((Var)("  Sprung bei %.2f s (%s): %.2f m"))%A(f[0],f[1],f[6].distance_to(samples[i-1][6])));
			}
		}
		Var flow=0.0;
		Var swimming=0;
		foreach(Var f2 in Iter(swim)){
			flow+=f2[2].x;
			if(f2[3]>0.85)swimming+=1;
		}
		flow/=maxf(1,swim.size());
		Var avg=0.0;
		foreach(Var v in Iter(speeds))avg+=v;
		avg/=maxf(1,speeds.size());
		Var spread=0.0;
		foreach(Var v2 in Iter(speeds))spread+=(v2-avg)*(v2-avg);
		spread=sqrt(spread/maxf(1,speeds.size()))/maxf(avg,0.001);
		Var resting=0;
		foreach(Var f3 in Iter(stop)){
			if(f3[3]<0.3)resting+=1;
		}
		print(((Var)("Entfernter Schwimmer (Client 2): %d Bilder beim Kraulen, geschätzte Fahrt %.2f m/s, Figurtempo %.2f m/s ± %.0f %%"))%A(swim.size(),flow,avg,spread*100));
		check("Netz: Schwimmpose bei Fahrt (statt Wassertreten)",swim.size()>60&&swimming>=swim.size()*0.95,((Var)("%d von %d Bildern"))%A(swimming,swim.size()));
		check("Netz: Fahrt aus 20-Hz-Snapshots plausibel",flow>3.2&&flow<4.7,((Var)("%.2f m/s (Server 3,9 m/s)"))%flow);
		check("Netz: Armzug läuft gleichmäßig vorwärts",back==0,((Var)("Rückwärtsschritte %d"))%back);
		check("Netz: nach dem Halt Wassertreten",stop.size()>20&&resting>=stop.size()*0.9,((Var)("%d von %d Bildern"))%A(resting,stop.size()));
		check("Netz: beim Abtauchen Kopf voran",pitch_min<(-1.3),((Var)("Körperneigung %.2f rad"))%pitch_min);
		check("Netz: Figur gleitet gleichmäßig (Zwischenlagen statt Nachziehen)",jumps==0&&spread<0.08,((Var)("Sprünge > 0,3 m je Bild: %d, Tempo-Schwankung %.0f %%"))%A(jumps,spread*100));
		print(((Var)("NETSWIM %s"))%A((fails==0?((Var)"PASS"):((Var)"FAIL"))));
		foreach(Var ch in Iter(c))ch.close();
		server.close();
		foreach(Var f4 in Iter(DirAccess.get_files_at("user://saves"))){
			if(T(f4.begins_with(slot))||T(f4.begins_with("qa-swim-")))DirAccess.remove_absolute("user://saves/"+f4);
		}
		quit(fails);
		return default;
	}
}
}
