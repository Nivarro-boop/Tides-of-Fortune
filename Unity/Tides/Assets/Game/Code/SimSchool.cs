#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimSchool : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var TITLES=A("Fahrt aufnehmen","Den Wind nutzen","Aufkreuzen","Wende und Halse","Ankern");
	public Var leg=0;
	public Var timer=0.0;
	public Var total=0.0;
	public Var stage=0;
	public Var start;
	public Var goal;
	public Var trail;
	public Var trimmed=false;
	public Var crossed=false;
	public Var last_yaw=0.0;
	public Var data=A();
	public Var success=false;
	public Var fault="";
	public Var hint="";
	public Var next_angle=90.0;
	public Var arrival=-1.0;
	public Var held_point;
	public Var last_speed=0.0;
	public Var approach=0.0;
	public Var old_task=0;

	public SimSchool()
	{
		start=Vector2.ZERO;
		goal=Vector2.ZERO;
		trail=Pack2();
		held_point=Vector2.ZERO;
	}
	public static SimSchool New()=>new SimSchool();

	public Var setup(Var index,Var s,Var world)
	{
		index=toint(index);
		leg=index;
		start=world.islands[1].p+Vec2(-94.0,202.0);
		s.p=start;
		s.yaw=deg_to_rad(A(90.0,90.0,75.0,120.0,180.0)[leg]);
		s.speed=0.0;
		s.sail_=0;
		last_yaw=s.yaw;
		goal=A(start+Vec2(185,0),start+Vec2(0,395),world.islands[1].p,start+Vec2(0,170),start+Vec2(0,75))[leg];
		if(leg==1)goal=start+Vec2(0,220);
		trail.append(start);
		return default;
	}

	public Var anchor_check(Var s)
	{
		if(leg!=4||T(s.anchor)||T(success))return default;
		arrival=s.body.vel.length();
		held_point=s.p;
		if(arrival>1.2)fault="Zu schnell geworfen";
		else if(s.body.area_.max()>0.05||s.sail_!=0)fault="Segel noch im Wind";
		else if(s.p.distance_to(goal)>7.0)fault="Außerhalb des Ankerplatzes";
		else if(s.body.depth>s.body.spec.rode)fault="Leine zu kurz";
		return default;
	}

	public Var step(Var s,Var dt)
	{
		if(T(success)||fault!="")return default;
		total+=dt;
		Var r=s.body;
		if(trail[-1].distance_to(s.p)>1.3)trail.append(s.p);
		if(trail.size()>600)trail.remove_at(0);
		if(T(r.trim_input)&&In(r.group,A(0,1,4)))trimmed=true;
		Var deg=fposmod(rad_to_deg(s.yaw),360.0);
		Var full=s.sail_==3&&r.area_.min()>0.97;
		Var steady=T(full)&&r.way>1.35&&absf(r.way-last_speed)/dt<0.013&&absf(r.omega)<0.035;
		last_speed=r.way;
		Var yaw_delta=angle_difference(last_yaw,s.yaw);
		if(leg==2&&stage==1&&last_yaw>0&&s.yaw<=0&&absf(yaw_delta)<0.1&&absf(s.yaw)<0.2)crossed=true;
		if(leg==3&&stage==1&&last_yaw>2.95&&s.yaw<(-2.95))crossed=true;
		last_yaw=s.yaw;
		Var qualifies=false;
		{
			Var t1_=leg;
			if(t1_==0){
				next_angle=90;
				hint="E ans Rad · W bis Stufe 3 · Kurs 090° halten";
				qualifies=T(full)&&r.way>=2.0&&absf(deg-90)<7;
			}
			else if(t1_==1){
				next_angle=(stage==0?((Var)120):((Var)180));
				hint=((Var)("Q/R kurz trimmen · Stufe 3 · %03d° einschwingen lassen"))%next_angle;
				qualifies=T(trimmed)&&T(steady)&&absf(deg-next_angle)<5;
			}
			else if(t1_==2){
				next_angle=(stage==0?((Var)75):((Var)285));
				hint=(stage==0?((Var)("075° halten · mit Schwung anluven")):(!T(crossed)?((Var)("U und A · Bug durch Nord · bei Rückwärtsfahrt D")):((Var)("Bug durch Nord · auf 285° abfallen"))));
				if(stage==1&&s.speed<(-0.1))hint="Rückwärtsfahrt · D, bei Vorwärtsfahrt wieder A";
				qualifies=r.vel.y<(-0.12)&&absf(deg-next_angle)<6&&s.speed>1.95&&(stage==0||T(crossed));
			}
			else if(t1_==3){
				next_angle=(stage==0?((Var)120):((Var)240));
				hint=(stage==0?((Var)("Mit Stufe 3 auf 120° Fahrt aufnehmen")):(!T(crossed)?((Var)("O und D · Heck durch Süd")):((Var)("Heck durch Süd · auf 240° mittschiffs"))));
				qualifies=s.speed>1.8&&absf(deg-next_angle)<6&&(stage==0||T(crossed));
			}
			else if(t1_==4){
				next_angle=180;
				Var distance=s.p.distance_to(goal);
				hint="W einmal · Stufe 1 · bei 28 m mit S bergen";
				if(s.sail_>1)hint="Mit S auf Stufe 1 reffen";
				else if(s.sail_==1&&distance<30)hint="S antippen · ganz bergen";
				else if(s.sail_==0&&approach>0)hint="Ausgleiten · im Kreis bei ≤ 2,3 kn Anker halten";
				if(s.sail_>0)approach=total;
				if(s.winch>0)hint="Anker sinkt · Leine läuft aus";
				if(T(s.anchor)){
					hint=SimBook.figures("Schwojen ist normal · Halt %.1f / 4 s",minf(4.0,r.secure));
					if(T(r.dragging))hint="Anker schleppt · Zug zu hoch";
					if(r.secure>=4&&arrival>=0){
						if(distance<=7)success=true;
						else {fault="Aus dem Kreis versetzt";}
					}
				}
				return default;
			}
		}
		timer=(T(qualifies)?timer+dt:((Var)0.0));
		if(timer>=(leg==1?((Var)6.0):((Var)3.0))){
			data.append(r.way/SimSailing.KN);
			stage+=1;
			timer=0.0;
			if(stage>=(leg==0?((Var)1):((Var)2)))success=true;
		}
		return default;
	}
}
}
