#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Bildtest für Schwimmen, Tauchen und Ego-Perspektive. Bilder: .work/swim_*.png</summary>
public sealed class TestSwimshots : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var session;
	public Var stage;
	public Var args;
	public Var t=0.0;
	public Var step=0;
	public Var ready=false;
	public Var taking=false;
	public Var heading=0.0;
	public Var spot;
	public Var errors=A();
	public Var slot="";
	// Zeitpunkt, Name, Ego, Kamera-Drehung gegen Schwimmrichtung, Blickneigung (Ego)
	public Var shots;

	public TestSwimshots()
	{
		hooks|=Hook.process;
		hooks|=Hook.physics_process;
		session=(Var)NetChannel.New();
		spot=Vector2.ZERO;
		shots=A(A(4.8,"crawl_side",false,1.35,0.07),A(7.0,"tread_side",false,1.35,0.07),A(7.9,"dive_down",false,1.45,0.07),A(9.3,"breast_side",false,1.45,0.07),A(10.5,"ego_under",true,0.0,0.15),A(13.8,"ego_crawl",true,0.0,0.16),A(15.6,"ego_deck",true,0.0,0.32),A(17.4,"ego_helm",true,0.0,0.18),A(19.6,"crawl_back",false,0.0,0.07));
	}
	public static TestSwimshots New()=>new TestSwimshots();

	public override Var _initialize()
	{
		fn("_boot").call_deferred();
		return default;
	}

	public Var _boot()
	{
		args=NetServer.arguments();
		slot="swimshots-"+str(Time.get_ticks_usec());
		session.solo("Finn",A(1,1,4,0,0,1,1,1),slot);
		session.sea.finish_build(session.who);
		session._home();
		stage=(Var)WorldStage.New();
		root.add_child(stage);
		stage.setup((Var)ArtStudio.New(),session.world,D("quality",toint(args.get("quality","2")),"reflections",true,"shadows",true,"follow",true,"shake",0.4,"sensitivity",1.0,"ego",false,"fov",55));
		Var ship=session.sea.fleet[1];
		for(long _j=0,_je=16;_j<_je;_j++){
			Var j=_j;
			Var dir=Vector2.UP.rotated(TAU*j/16.0);
			Var p=ship.p+dir*9.0;
			if(session.world.floor_y(p)<(-5.5)&&session.world.floor_y(p+dir*14.0)<(-5.5)&&session.world.ground(p)<(-0.6)){
				spot=p;
				heading=SimBook.heading(dir);
				break;
			}
		}
		ready=true;
		return default;
	}

	public Var _into_water(Var u)
	{
		if(u.deck!=0)session.sea.leave_deck(u);
		u.p=spot;
		u.y=-0.57;
		u.vy=0.0;
		u.wet=true;
		u.on_floor=false;
		return default;
	}

	public override Var _physics_process(Var dt)
	{
		if(!T(ready))return (Var)false;
		t+=dt;
		Var input=Vector2.ZERO;
		Var flags=0;
		Var u=session.sea.players[1];
		if(t>2.0&&step==0){
			_into_water(u);
			step=1;
		}
		if(step==1&&t<5.5)input=SimBook.fwd(heading);
		if(t>7.1&&t<10.6){
			flags=SimSea.DIVE;
			input=SimBook.fwd(heading)*0.8;
		}
		if(t>10.6&&t<12.4)flags=SimSea.RISE;
		if(t>10.6&&t<14.0)input=SimBook.fwd(heading);
		if(t>14.2&&step==1){
			session.sea.board(u,1);
			step=2;
		}
		if(t>14.6&&t<15.4)input=SimBook.fwd(session.sea.fleet[1].yaw)*0.5;
		if(t>16.0&&step==2){
			session.@do("helm");
			step=3;
		}
		if(t>17.8&&step==3){
			session.@do("helm");
			_into_water(u);
			step=4;
		}
		if(step==4)input=SimBook.fwd(heading);
		session.input(input,heading,flags);
		session.update(dt);
		return (Var)false;
	}

	public override Var _process(Var dt)
	{
		if(!T(ready))return (Var)false;
		if(!T(shots.is_empty())){
			Var shot=shots[0];
			{Var t1_=stage.conf;t1_.ego=shot[2];}
			{Var t2_=stage.camera;t2_.ego=shot[2];}
			if(T(shot[2])){
				{Var t3_=stage.camera;t3_.tilt=shot[4];}
				if(step<3||step==4){{Var t4_=stage.camera;t4_.desired_yaw=heading;}}
			}
			else{
				{Var t5_=stage.camera;t5_.desired_yaw=wrapf(heading+shot[3],-PI,PI);}
				{Var t6_=stage.camera;t6_.zoom=0.42;}
			}
			{Var t7_=stage.camera;t7_.manual=2.0;}
		}
		stage.drive(dt,session,false);
		session.effects.clear();
		session.messages.clear();
		if(!T(shots.is_empty())&&!T(taking)&&t>=shots[0][0])_capture(shots.pop_front());
		if(T(shots.is_empty())&&!T(taking)){
			print(((Var)("SWIMSHOTS %s errors=%s"))%A((T(errors.is_empty())?((Var)"PASS"):((Var)"FAIL")),str(errors)));
			session.close();
			// Eigenen Test-Spielstand entfernen.
			foreach(Var f in Iter(DirAccess.get_files_at("user://saves"))){
				if(T(f.begins_with(slot)))DirAccess.remove_absolute("user://saves/"+f);
			}
			quit(errors.size());
		}
		return (Var)false;
	}

	public Var _capture(Var shot)=>Co.Run(_capture_co(shot));
	async System.Threading.Tasks.Task<Var> _capture_co(Var shot)
	{
		taking=true;
		await Co.Wait(RenderingServer.frame_post_draw);
		Var u=session.sea.players[1];
		Var filename="res://.work/swim_"+shot[1]+".png";
		root.get_texture().get_image().save_png(filename);
		Var item=stage.actors.sailors.get(1,D());
		Var pitch=(!T(item.is_empty())?item.node_.swim_pitch:((Var)0.0));
		print(((Var)("CAPTURE %s state=%d y=%.2f deck=%d helm=%s flow=%s pitch=%.2f"))%A(filename,u.state_,u.y,u.deck,u.helm_,str(item.get("flow",Vector2.ZERO)),pitch));
		Var want=D("crawl_side",5,"tread_side",5,"dive_down",6,"breast_side",6,"ego_under",6,"ego_crawl",5,"ego_deck",0,"ego_helm",4,"crawl_back",5)[shot[1]];
		if(u.state_!=want&&!((want==0&&In(u.state_,A(0,1)))))errors.append(((Var)("%s: Zustand %d statt %d"))%A(shot[1],u.state_,want));
		taking=false;
		return default;
	}
}
}
