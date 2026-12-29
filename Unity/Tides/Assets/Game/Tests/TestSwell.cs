#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Waves, hull motion and contact: swell, following the surface, heel, crew weight, recoil, shore and rammed ships.</summary>
public sealed class TestSwell : SceneTree
{
	public static readonly Var LOOK=A(1,1,4,0,0,1,0,2);
	int fails;
	public TestSwell(){}
	public static TestSwell New(){var o=new TestSwell();o._init();return o;}

	void Check(string name,bool ok,string info)
	{
		print((ok?"PASS  ":"FAIL  ")+name+"   "+info);
		if(!ok)fails++;
	}
	static string F(double v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
	static double Deg(double v)=>v*180/Math.PI;

	static (SimSailing r,Var s,Var d) Hull(int hull,double yaw)
	{
		var d=SimBook.hero("Mara",LOOK);
		d.hull_=hull;
		d.hp=SimBook.max_hp(d);
		var r=SimSailing.New(hull);
		var s=D("p",Vec2(800.0,900.0),"yaw",yaw,"speed",0.0,"sail",3,"anchor",false,"line",false,"winch",0.0,"steer",0.0);
		return (r,s,d);
	}

	void Sea()
	{
		foreach(double rough in new[]{0.19,0.44,1.0,2.1}){
			double hi=-9,lo=9,steep=0;
			for(int i=0;i<6000;i++){
				double x=i*0.37%211,z=i*1.93%173,t=i*0.11;
				double y=SimSailing.Level(x,z,t,rough);
				hi=Math.Max(hi,y);lo=Math.Min(lo,y);
				steep=Math.Max(steep,Math.Abs(SimSailing.Level(x+0.2,z,t,rough)-y)/0.2);
			}
			print("      swell "+F(rough)+": "+F(lo)+" to "+F(hi)+" m, steepest "+F(Deg(Math.Atan(steep)))+" deg");
			if(rough<0.5)Check("Harbour stays calm",hi<0.2&&lo>-0.2,F(hi));
			if(rough>2)Check("Storm builds real seas",hi>0.9&&hi<2.0&&steep<0.6,F(hi));
		}
	}

	void Ride()
	{
		for(int hull=0;hull<6;hull++)foreach(double yaw in new[]{0.4,2.4,4.0}){
			var (r,s,d)=Hull(hull,yaw);
			r.air=Vec2(6.0,11.0);r.swell=2.1;r.comfort=true;r.steering_help=true;r.easy_cruise=true;
			double off=0,roll=0,pitch=0,low=9,fast=0,slow=99,top=0;int slams=0;
			for(int i=0;i<3600;i++){
				double t=100+i/60.0;
				r.order=clampf(angle_difference(s.yaw,yaw)*1.5,-0.6,0.6);
				r.step(s,d,1/60.0,t);
				if(r.slam>0)slams++;
				if(i<300)continue;
				double y=SimSailing.Level(s.p.x.R,s.p.y.R,t,2.1);
				off=Math.Max(off,Math.Abs(r.height.R-y));
				roll=Math.Max(roll,Math.Abs(r.roll.R));pitch=Math.Max(pitch,Math.Abs(r.pitch.R));
				double v=s.speed.R;fast=Math.Max(fast,v);slow=Math.Min(slow,v);top=Math.Max(top,r.wave_hit.R);
				for(int k=0;k<6;k++){
					var q=Vec2((k%2==0?-0.45:0.45)*SimBook.WIDTH[hull].R,(k/2-1)*0.36*SimBook.LENGTH[hull].R);
					var at=s.p+q.rotated(s.yaw);
					low=Math.Min(low,SimBook.DECK+r.height.R-r.roll.R*q.x.R-r.pitch.R*q.y.R-SimSailing.Level(at.x.R,at.y.R,t,2.1));
				}
			}
			string info="hull "+hull+" yaw "+F(yaw)+": off "+F(off)+" roll "+F(Deg(roll))+" pitch "+F(Deg(pitch))+" freeboard "+F(low)+" speed "+F(slow)+"-"+F(fast)+" slams "+slams+" hit "+F(top);
			Check("Storm: hull rides the sea",roll<0.5&&pitch<0.36&&low>-0.3&&slow>1.5&&slams<40,info);
		}
	}

	void Turn()
	{
		for(int hull=0;hull<6;hull+=1){
			var (r,s,d)=Hull(hull,0);
			r.air=Vec2(0.0,-0.01);r.comfort=true;r.steering_help=true;r.easy_cruise=true;
			for(int i=0;i<900;i++)r.step(s,d,1/60.0,i/60.0);
			double straight=r.roll.R,lean=0;
			r.order=0.61;
			for(int i=900;i<1100;i++){r.step(s,d,1/60.0,i/60.0);lean=Math.Max(lean,-r.roll.R);}
			Check("Fast turn to starboard leans to port",lean>0.02&&lean<0.3&&Math.Abs(straight)<0.02,"hull "+hull+" "+F(Deg(lean))+" deg at "+F(s.speed.R)+" m/s");
		}
	}

	void Crew()
	{
		foreach(int hull in new[]{0,5}){
			var (r,s,d)=Hull(hull,0);
			s.sail_=0;
			r.ballast=Vec2(SimBook.WIDTH[hull]*0.4*SimSailing.CREW_WEIGHT,0.0);
			for(int i=0;i<900;i++)r.step(s,d,1/60.0,i/60.0);
			double a=Deg(r.roll.R);
			Check(hull==0?"Dinghy leans to the crew":"Frigate hardly notices one sailor",hull==0?a>1&&a<8:a>=0&&a<0.6,F(a)+" deg");
		}
	}

	(Var sea,Var u,Var ship) Fresh(int hull)
	{
		var sea=(Var)SimSea.New(1877);
		var u=sea.join(1,"qa-swell","Mara",LOOK);
		var data=u.d;data.hull_=hull;data.assist=true;
		sea.finish_build(u.id);
		sea.spawn_boat(u,0);
		var ship=sea.fleet[u.id];
		u.deck=ship.id;u.p=ship.p;u.y=SimBook.DECK;
		ship.anchor=false;ship.line_=false;
		return (sea,u,ship);
	}

	void Shore()
	{
		var (sea,u,ship)=Fresh(1);
		var isle=sea.world.islands[sea.world.at(sea.world.dock(0))];
		var body=ship.body;
		// Many runs at the coast from all sides. The part of the speed towards the coast is lost, the part along it stays.
		int hits=0,bad=0;double into=0,along=0;bool inside=false;
		for(int k=0;k<48;k++){
			var from=isle.p+Vector2.UP.rotated(k*0.262+0.3)*(isle.r+45.0);
			if(!T(sea._ship_clear(from,0.0,1,body.draft)))continue;
			ship.p=from;
			ship.yaw=wrapf(SimBook.heading(from.direction_to(isle.p))+(k%3-1)*0.9,-PI,PI);
			ship.sail_=0;body.set_area(0);
			if(!T(sea._ship_clear(from,ship.yaw,1,body.draft)))continue;
			body.vel=SimBook.fwd(ship.yaw)*6.0;body.omega=0.0;
			var mark=ship.last_bump;
			for(int i=0;i<900;i++){
				sea.age+=1/60.0;
				var was=body.vel+SimBook.fwd(ship.yaw)*0.03;
				body.vel=was;
				var touch=sea._shore_contact(ship.p+was/60.0,ship.yaw,1,body.draft);
				sea.steer(ship,1/60.0);
				if(!T(sea._ship_clear(ship.p,ship.yaw,1,body.draft)))inside=true;
				if(ship.last_bump==mark)continue;
				if(touch.size()<3)break;
				Var n=touch[1];
				double a=-was.dot(n).R,b=Math.Abs(was.dot(Vec2(-n.y,n.x)).R);
				double b2=Math.Abs(body.vel.dot(Vec2(-n.y,n.x)).R),a2=-body.vel.dot(n).R;
				hits++;
				if(a2>a*0.8+0.2||b2<b-a*0.6-0.4)bad++;
				into+=a2/Math.Max(a,0.1);along+=b2/Math.Max(b,0.1);
				break;
			}
			for(int i=0;i<60;i++){sea.steer(ship,1/60.0);if(!T(sea._ship_clear(ship.p,ship.yaw,1,body.draft)))inside=true;}
		}
		Check("Coast takes the speed towards it and leaves the rest",hits>12&&bad==0&&!inside,hits+" touches, "+bad+" odd, inside land "+inside+", kept towards "+F(into/hits)+", along "+F(along/hits));
	}

	void Guns()
	{
		var (sea,u,ship)=Fresh(3);
		var body=ship.body;
		for(int i=0;i<300;i++)if(sea.world.at(Vec2(400.0+i*9,700.0))==(-1)&&!T(sea.world.safe(Vec2(400.0+i*9,700.0)))){ship.p=Vec2(400.0+i*9,700.0);break;}
		u.p=ship.p;
		u.yaw_input=ship.yaw+PI/2;
		sea.fire(u);
		double kick=body.vertical.x.R;
		Check("Broadside to starboard heels the ship to port",kick<-0.05,F(kick)+" rad/s");
		body.prepare(ship,u.d);
		// Ram the bow of a foreign ship: it must swing round and calm down again.
		var n=sea._spawn(1,ship.p+Vec2(0.0,60.0),1,2);
		n.yaw=PI/2;n.speed=0.0;
		ship.p=n.p+Vec2(SimBook.LENGTH[n.hull_]*0.33,-(SimBook.LENGTH[3]*0.5+SimBook.WIDTH[n.hull_]*0.5+0.3));
		ship.yaw=PI;body.vel=Vec2(0.0,5.0);body.omega=0.0;
		double swing=0;
		for(int i=0;i<60;i++){ship.p+=body.vel/60.0;sea.age+=1/60.0;sea.ship_contacts(1/60.0);swing=Math.Max(swing,Math.Abs(n.get("spin",0.0).R));}
		ship.p-=Vec2(0.0,40.0);
		for(int i=0;i<360;i++)sea.ship_contacts(1/60.0);
		Check("Rammed at the bow a foreign ship swings round",swing>0.1&&Math.Abs(n.get("spin",0.0).R)<0.05,F(swing)+" rad/s, afterwards "+F(n.get("spin",0.0).R));
	}

	public Var _init()
	{
		Sea();Ride();Turn();Crew();Shore();Guns();
		print("SWELL "+(fails==0?"PASS":"FAIL")+" "+fails);
		quit(fails);
		return default;
	}
}
}
