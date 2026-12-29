#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestCourse : SceneTree
{
	public Var c;
	public Var failures=0;

	public TestCourse()
	{
		c=(Var)NetChannel.New();
	}
	public static TestCourse New(){var o=new TestCourse();o._init();return o;}

	public Var _init()
	{
		c.train("Mara",A(1,1,4,0,0,1,0,2),4);
		Var sea=c.sea;
		for(long _lesson=1,_lessone=9;_lesson<_lessone;_lesson++){
			Var lesson=_lesson;
			sea.command(1,"drill",lesson);
			Var s=sea.fleet[1];
			Var r=s.body;
			Var school=sea.course_;
			Var count=sea.drills;
			Var command=false;
			Var on=false;
			Var mooring=-1;
			Var drop=-1;
			if(lesson==4)sea.command(1,"interact");
			for(long _i=0,_ie=9600;_i<_ie;_i++){
				Var i=_i;
				Var delta=sea.training_goal()-s.p;
				Var target=0.0;
				Var steer=0;
				Var mask=0;
				Var reef=0;
				if(lesson<=3){
					if(lesson==2)target=(delta.y<(-6)?clampf(atan2(delta.x,maxf(9.0,-delta.y)),0.0,0.30):((Var)0.0));
					if(delta.y>(-((lesson==2?((Var)28):((Var)23))))&&s.sail_>0)reef=1;
					if(lesson<=2&&mooring<0&&absf(delta.y)<4.0&&r.vel.length()<=1.19){
						sea.command(1,"lines");
						if(T(s.line_)){
							print("secured ",lesson," ",sea.result);
							mooring=i;
						}
					}
					if(mooring>=0){
						if(i==mooring+170)sea.command(1,"lines");
						if(i>mooring+175&&s.sail_==0)reef=1;
						target=0.0;
					}
					if(lesson==3){
						if(delta.length()<3.9&&drop<0)drop=i;
						if(drop>=0&&i<drop+50)mask=sea.BRAKE;
						if(sea.drill_stage==2)mask=sea.BRAKE;
					}
					if(sea.drills>count)break;
				}
				else{
					if(T(school.success))break;
					if(i<95)reef=-1;
					if(lesson==5&&i>=1100&&i<1112)mask=sea.GUARD;
					if(In(lesson,A(6,7))&&school.stage==1&&!T(command)){
						sea.command(1,"rig",(lesson==6?((Var)3):((Var)4)));
						command=true;
					}
					target=deg_to_rad(school.next_angle);
					if(lesson==8){
						reef=(i<4?((Var)(-1)):((Var)0));
						if(delta.y<28&&s.sail_>0)reef=1;
						if(delta.length()<6.8&&drop<0)drop=i;
						if(drop>=0&&i<drop+52)mask=sea.BRAKE;
					}
				}
				Var turn=clampf(angle_difference(s.yaw,target)*2.0-r.omega*2.7,-0.5,0.5);
				if(lesson==6&&T(command)&&s.speed<0.7)turn=(s.speed<(-0.15)?((Var)0.46):((Var)0.0));
				if(lesson==2){
					turn=clampf(angle_difference(s.yaw,target)*1.4-r.omega*2.0,-0.42,0.42);
					if(s.speed<0)turn=-turn;
				}
				if(absf(turn-r.order)>0.012)steer=signi(roundi((turn-r.order)*100.0));
				if(absf(turn)<0.009&&absf(r.order)>0.009)sea.command(1,"rig",0);
				sea.set_input(1,Vec2(steer,reef),0,mask);
				sea.update(SimSailing.STEP);
				if(i%900==0){
					print("  ",i/60," ",s.p,((Var)(" v=%.2f yaw=%.1f rud=%.2f "))%A(s.speed,rad_to_deg(s.yaw),r.order),s.sail_," ",(T(school)?school.stage:sea.drill_stage));
				}
			}
			Var passed=(T(school)?school.success:((Var)(sea.drills>count)));
			print("LESSON ",lesson," ",(T(passed)?((Var)"PASS"):((Var)"FAIL"))," ",s.p," ",(T(school)?school.fault:sea.result)," ",(T(school)?school.total:((Var)0))," ",(T(school)?school.data:A()));
			if(!T(passed))failures+=1;
		}
		c.close();
		quit(failures);
		return default;
	}
}
}
