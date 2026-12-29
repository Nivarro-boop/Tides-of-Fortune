#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Messung Segelkern: CPU-Zeit, Speicher und Snapshotgröße mit 1, 8 und 32 Schiffen. Start: python Unity/Tools/Test.py sail_bench Messaufbau: ein Prozess, kein Rendering. (a) nur SimSailing.cs.step() je Schiff, 12 kn Wind, Seegang 1,5; (b) komplette Serversimulation sea.update() mit N Spielern, jeder am Ruder seiner Brigg unter Vollzeug, Schiffe auf offenem Wasser im Abstand von 40 m; (c) Snapshotgröße Wire.pack(local_state) für Spieler 1,</summary>
public sealed class TestSailBench : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);

	public TestSailBench()
	{
	}
	public static TestSailBench New(){var o=new TestSailBench();o._init();return o;}

	public Var _init()
	{
		Var lines=A(((Var)("Messung Segelkern  %s  Runtime %s  %s"))%A(Time.get_datetime_string_from_system(),Engine.get_version_info().string_,OS.get_processor_name()));
		foreach(Var n in Iter(A(1,8,32))){
			Var rigs=A();
			foreach(Var i in Iter(n)){
				Var d=SimBook.hero("Mara",LOOK);
				d.hull_=3;
				Var r=(Var)SimSailing.New(3);
				r.air=Vec2(3.0,6.0);
				r.swell=1.5;
				rigs.append(A(r,d,D("p",Vec2(i*40.0,0.0),"yaw",1.2,"speed",0.0,"sail",3,"anchor",false,"line",false,"winch",0.0,"steer",0.0)));
			}
			Var t0=Time.get_ticks_usec();
			for(long _k=0,_ke=3600;_k<_ke;_k++){
				Var k=_k;
				foreach(Var x in Iter(rigs))x[0].step(x[2],x[1],SimSailing.STEP,k*SimSailing.STEP);
			}
			Var us=tofloat(Time.get_ticks_usec()-t0)/(3600.0*n);
			lines.append(((Var)("Kern   %2d Schiffe: %.1f µs je Schiff und Physikschritt · %.2f ms je Schritt gesamt · %.2f %% eines 16,7-ms-Schritts"))%A(n,us,us*n/1000.0,us*n/16667.0*100.0));
		}
		foreach(Var n2 in Iter(A(1,8,32))){
			Var mem0=OS.get_static_memory_usage();
			Var sea=(Var)SimSea.New(1877);
			Var @base=sea.world.islands[1].p+Vec2(0,sea.world.islands[1].r+300.0);
			Var mem1=OS.get_static_memory_usage();
			foreach(Var i2 in Iter(n2)){
				Var u=sea.join(i2+1,"bench-"+str(i2),"Kapitän "+str(i2),LOOK);
				{Var t1_=u.d;t1_.build_=SimBook.BUILT;}
				{Var t2_=u.d;t2_.hull_=3;}
				Var ship=sea.fleet[u.id];
				ship.body=(Var)SimSailing.New(3);
				ship.p=@base+Vec2((i2%8)*40.0,floori(i2/8.0)*40.0);
				ship.yaw=1.2;
				ship.anchor=false;
				ship.line_=false;
				sea.board(u,u.id,true);
				ship.sail_=3;
			}
			Var mem2=OS.get_static_memory_usage();
			for(long _k2=0,_k2e=120;_k2<_k2e;_k2++){
				Var k2=_k2;
				foreach(Var i3 in Iter(n2))sea.set_input(i3+1,Vector2.ZERO,0,0);
				sea.update(SimSailing.STEP);
			}
			Var t02=Time.get_ticks_usec();
			Var ticks=1200;
			Var bytes=0;
			foreach(Var k3 in Iter(ticks)){
				foreach(Var i4 in Iter(n2))sea.set_input(i4+1,Vec2(0.0,0.0),0,0);
				sea.update(SimSailing.STEP);
				if(k3%3==0)bytes+=NetWire.pack(NetWire.local_state(sea,sea.players[1])).size();
			}
			Var ms=tofloat(Time.get_ticks_usec()-t02)/ticks/1000.0;
			Var snap=tofloat(bytes)/(ticks/3.0);
			lines.append(((Var)("Server %2d Schiffe: %.3f ms je sea.update() · %.1f µs je Schiff · Speicher Welt %.1f MB, je Schiff+Spieler %.1f kB · Snapshot %.0f B → %.1f kB/s je Client bei 20 Hz"))%A(n2,ms,ms*1000.0/n2,(mem1-mem0)/1e6,(mem2-mem1)/1024.0/n2,snap,snap*20.0/1000.0));
		}
		foreach(Var l in Iter(lines))print(l);
		Var f=FileAccess.open("res://.work/sail_bench.txt",FileAccess.WRITE);
		foreach(Var l2 in Iter(lines))f.store_line(l2);
		f.close();
		quit();
		return default;
	}
}
}
