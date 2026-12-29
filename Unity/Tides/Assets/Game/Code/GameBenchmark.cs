#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Repeatable voyage using the ordinary client commands and movement validation.</summary>
public sealed class GameBenchmark : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public Var limit=45.0;
	public Var port=0;
	public Var number=1;
	public Var quality=2;
	public Var begin=0;
	public Var started=0;
	public Var last=0;
	public Var phase=0;
	public Var due=0.0;
	public Var clock=0.0;
	public Var max_peers=1;
	public Var max_dist=0.0;
	public Var is_helm=false;
	public Var continued=false;
	public Var steps=A();
	public Var gpu_times=A();
	public Var cpu_times=A();
	public Var stats=A();
	public Var frame_counter=0;
	public Var viewport;
	public Var flags=D();
	public Var level=0;
	public Var done=false;
	public Var status="";
	public Var timer=0.0;
	public Var custom_aa=0;
	public Var chart_opened=false;
	public Var inspect=false;
	public Var screenshots=A();
	public Var capture=0;

	public GameBenchmark()
	{
	}
	public static GameBenchmark New()=>new GameBenchmark();

	public Var configure(Var client,Var args)
	{
		limit=clampf(tofloat(args.get("benchmark",45)),8.0,180.0);
		port=toint(args.get("bench-join",0));
		number=clampi(toint(args.get("bench-index",1)),1,32);
		quality=clampi(toint(args.get("quality",2)),0,3);
		custom_aa=clampi(toint(args.get("aa",(quality>1?((Var)1):((Var)0)))),0,3);
		inspect=args.has("bench-shots");
		client.qa="bench-"+str(toint(Time.get_unix_time_from_system()))+"-"+str(OS.get_process_id())+"-";
		{Var t1_=client.options;t1_.quality_=quality;}
		{Var t2_=client.options;t2_.aa=custom_aa;}
		{Var t3_=client.options;t3_.fps_limit=clampi(toint(args.get("cap",0)),0,300);}
		{Var t4_=client.options;t4_.name_="Lotse "+str(number);}
		{Var t5_=client.options.look_;t5_[4]=number%8;}
		{Var t6_=client.options;t6_.stats=true;}
		{Var t7_=client.options;t7_.volume=0.6;}
		begin=Time.get_ticks_usec();
		screenshots=A(0.78,2.4,6.1,11.0,14.4,17.4,18.3,20,24,33,40,44);
		return default;
	}

	public Var start(Var client)
	{
		viewport=client.get_viewport().get_viewport_rid();
		RenderingServer.viewport_set_measure_render_time(viewport,true);
		if(port>0)client.join_game("127.0.0.1",port,"");
		else {client.start_solo(0,1877);}
		return default;
	}

	public Var advance(Var n)
	{
		n=toint(n);
		phase=n;
		due=clock+0.42;
		print("VOYAGE ",n," ",snappedf(clock,0.01));
		return default;
	}

	public Var controls(Var client,Var dt)
	{
		Var session=client.net;
		Var me=session.view_.me_;
		Var ship=session.view_.ships[me.id];
		Var chart=session.world;
		Var cache=chart.islands[1].cache;
		Var @out=Vector2.ZERO;
		Var mask=0;
		Var aim=me.yaw;
		clock+=dt;
		max_dist=maxf(max_dist,me.p.distance_to(chart.spawn(0)));
		max_peers=maxi(max_peers,session.meta_.size());
		is_helm=T(is_helm)||T(me.helm_);
		if(T(me.helm_)){
			Var goal=(phase<6?cache:chart.dock(0)+Vec2(7,0));
			Var dist=ship.p.distance_to(goal);
			Var turns=angle_difference(ship.yaw,SimBook.heading(ship.p.direction_to(goal)));
			if(In(phase,A(1,6))&&dist<(phase==1?((Var)18):((Var)13))+absf(ship.speed)*0.65+ship.speed*ship.speed/12.4){
				mask=SimSea.BRAKE;
				if(absf(ship.speed)<0.48)advance(phase+1);
			}
			else if(In(phase,A(1,6))){
				Var turning=absf(turns)>0.34&&ship.p.y>57.0;
				// A/D verstellen den Ruder-Sollwinkel (SimSailing.cs): Regler auf Kursfehler und Drehrate.
				Var want=clampf(turns*2.0-ship.rig.omega*2.7,-0.5,0.5);
				Var rudder=(absf(want-ship.rig.order)>0.012?signf(roundf((want-ship.rig.order)*100.0)):((Var)0.0));
				@out=Vec2(rudder,(T(turning)&&ship.sail_==1?((Var)0):(T(turning)&&ship.sail_>1?((Var)1):((Var)(-1)))));
				if(T(ship.anchor)&&ship.winch==0)session.@do("anchor");
				// Breitseite: Der Bot bedient keine Geschütze, er feuert direkt über die lokale Simulation.
				if(phase==1&&ship.p.y>102&&ship.p.y<121&&T(session.sea)){
					Var u=session.sea.players.get(session.who,D());
					if(!T(u.is_empty())){
						u.yaw_input=ship.yaw+PI/2;
						session.sea.fire(u);
					}
				}
			}
			else {mask=SimSea.BRAKE;}
			if(phase==2&&clock>=due){
				session.@do("land");
				advance(3);
			}
			else if(phase==7&&clock>=due&&session.view_.port>=0){
				session.@do("deliver");
				advance(8);
			}
			else if(phase==8&&clock>=due){
				session.@do("upgrade",1);
				session.@do("helm");
				advance(9);
			}
			else if(phase==9&&clock>due&&T(me.helm_)){
				session.@do("helm");
				due=clock+1.0;
			}
		}
		else if(clock>due){
			if(phase==0&&clock>1.36){
				if(T(session.sea)&&T(session.sea.unfinished(session.who)))session.sea.finish_build(session.who);
				session.@do("helm");
				advance(1);
			}
			else if(phase==1||phase==6){
				session.@do("helm");
				due=clock+0.66;
			}
			else if(phase==3){
				if(me.p.distance_to(cache)>1.6){
					@out=me.p.direction_to(cache);
					mask=SimSea.RUN;
				}
				else{
					session.@do("interact");
					advance(4);
				}
			}
			else if(phase==4){
				if(!T(session.d.quest.is_empty())&&session.d.quest.now>0)advance(5);
				else if(clock>due+1.1){
					session.@do("interact");
					due=clock;
				}
			}
			else if(phase==5){
				if(me.p.distance_to(ship.p)>2.35){
					@out=me.p.direction_to(ship.p);
					mask=SimSea.RUN;
				}
				else{
					session.@do("helm");
					advance(6);
				}
			}
			else if(phase>=9){
				{Var t8_=client.stage.camera;t8_.desired_yaw+=dt*0.25;}
				if(phase==9){
					session.@do("land");
					advance(10);
				}
				else if(phase==10&&me.deck==0){
					if(me.p.distance_to(chart.spawn(0))>1.32)@out=me.p.direction_to(chart.spawn(0));
					else {advance(11);}
				}
			}
		}
		if(!T(me.helm_)&&@out.length()>0)aim=SimBook.heading(@out);
		return A(@out,aim,mask);
	}

	public Var _p(Var samples,Var f)
	{
		f=tofloat(f);
		if(T(samples.is_empty()))return tofloat(-1);
		return tofloat(snappedf(samples[clampi(floori(f*samples.size()),0,samples.size()-1)],0.001));
	}

	public Var frame(Var client)
	{
		if(T(done)||T(client.quitting))return default;
		Var now=Time.get_ticks_usec();
		if(!T(client.playing)){
			if(client.failure!=""||now-begin>20000000){
				done=true;
				print("BENCH_FAIL ",client.failure);
				client.quit_game();
			}
			return default;
		}
		if(started==0){
			started=now;
			last=now;
			print("BENCH_START ",JSON.stringify(D("window",str(DisplayServer.window_get_size()),"startup_ms",(now-begin)/1000.0,"preset",quality,"aa",custom_aa,"display",DisplayServer.get_name())));
			return default;
		}
		Var t=(now-started)/1000000.0;
		if(T(inspect)&&capture<screenshots.size()&&t>=screenshots[capture]){
			Var image=client.get_viewport().get_texture().get_image();
			image.save_png("user://"+client.qa+"shot"+str(capture)+".png");
			capture+=1;
		}
		if(t>1.05){
			steps.append((now-last)/1000.0);
			Var gpu=RenderingServer.viewport_get_measured_render_time_gpu(viewport);
			Var cpu=RenderingServer.viewport_get_measured_render_time_cpu(viewport);
			if(gpu>0&&gpu<150)gpu_times.append(gpu);
			if(cpu>0&&cpu<150)cpu_times.append(cpu);
			if(t>=frame_counter+1){
				frame_counter+=1;
				Var sample=D("t",snappedf(t,0.01),"phase",phase,"fps",Engine.get_frames_per_second(),"objects",toint(Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME)),"primitives",toint(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)),"draws",toint(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)),"gpu_bytes",toint(Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)),"gpu_ms",gpu,"cpu_ms",cpu);
				print("PERF ",JSON.stringify(sample));
				stats.append(sample);
			}
		}
		last=now;
		if(t<limit)return default;
		Var avg=steps.size()*1000.0/maxf(0.001,steps.reduce(Lam(_q7=>{Var a=Arg(_q7,0);Var b=Arg(_q7,1);return a+b;}),0.0));
		steps.sort();
		cpu_times.sort();
		gpu_times.sort();
		Var net=client.net;
		Var report=D("seconds",t,"preset",quality,"frames",steps.size(),"fps",snappedf(avg,0.1),"median_ms",_p(steps,0.5),"p95_ms",_p(steps,0.95),"p99_ms",_p(steps,0.99),"worst_ms",_p(steps,1.0),"gpu_median_ms",_p(gpu_times,0.5),"cpu_median_ms",_p(cpu_times,0.5),"network",net.stats,"clients",max_peers,"helm",is_helm,"travel",max_dist,"finished",net.d.done,"parts",net.d.parts,"gold",net.d.gold,"stage",phase,"slot",client.qa,"screenshots",capture);
		print("BENCH_RESULT ",JSON.stringify(report));
		RenderingServer.viewport_set_measure_render_time(viewport,false);
		done=true;
		client.quit_game();
		return default;
	}
}
}
