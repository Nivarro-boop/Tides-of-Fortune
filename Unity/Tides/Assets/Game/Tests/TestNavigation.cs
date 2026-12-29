#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestNavigation : SceneTree
{

	public TestNavigation()
	{
	}
	public static TestNavigation New(){var o=new TestNavigation();o._init();return o;}

	public Var _init()
	{
		Var sea=(Var)SimVoyage.New();
		sea.world=(Var)SimChart.New();
		Var u=sea.join(1,"captain","Maria",A(0,0,0,0,0,0,0,0));
		Var v=sea.join(2,"crew","Miro",A(0,1,1,1,1,1,1,1));
		sea.finish_build(1);
		sea.finish_build(2);
		v.crew_=u.id;
		Var s=sea.fleet[1];
		print("At spawn: ",sea.find_focus(u),"  ",s.p);
		assert(In(sea.find_focus(u)[0],A("board","ferry")));
		sea.board(u,1,true);
		sea.board(v,1);
		// Festes Wetter: Wind aus Nord, das Schiff legt nach Süden ab.
		sea.wind=PI;
		sea.anchor_order(s);
		for(long _i=0,_ie=300;_i<_ie;_i++){
			Var i=_i;
			sea.age+=1.0/60;
			sea.steer(s,1.0/60);
		}
		assert(!T(s.anchor)&&s.winch==0);
		sea.set_input(1,Vector2.UP,PI,0);
		sea.set_input(2,Vector2.RIGHT,0,0);
		Var start=s.p;
		for(long _i2=0,_i2e=1200;_i2<_i2e;_i2++){
			Var i2=_i2;
			sea.age+=1.0/60;
			if(i2==200)sea.set_input(1,Vector2.ZERO,PI,0);
			sea.steer(s,1.0/60);
			sea._walk(u,1.0/60);
			sea._walk(v,1.0/60);
		}
		print(((Var)("Fahrt nach Süden: %.1f m, %.2f m/s"))%A(s.p.y-start.y,s.speed));
		assert(s.p.y>start.y+10);
		assert(s.sail_==3);
		assert(v.deck==1);
		assert(v.p.distance_to(s.p)<3.1);
		// Anker per gehaltener Taste: Segel werden geborgen, das Schiff läuft aus, bis der Anker hält.
		sea.set_input(1,Vector2.ZERO,PI,SimVoyage.BRAKE);
		for(long _i3=0,_i3e=3600;_i3<_i3e;_i3++){
			Var i3=_i3;
			sea.age+=1.0/60;
			sea.steer(s,1.0/60);
			sea._walk(u,1.0/60);
			if(i3>60&&T(s.anchor)&&s.body.secure>1.0)break;
		}
		print(((Var)("Anker hält: %s, Segel %d, %.2f m/s"))%A(s.anchor,s.sail_,s.speed));
		assert(s.sail_==0&&T(s.anchor)&&absf(s.speed)<0.3);
		sea.ashore(u);
		for(long _i4=0,_i4e=80;_i4<_i4e;_i4++){
			Var i4=_i4;
			sea._walk(u,1.0/60);
		}
		assert(u.wet);
		sea.set_input(1,Vector2.ZERO,PI,SimVoyage.DIVE);
		for(long _i5=0,_i5e=80;_i5<_i5e;_i5++){
			Var i5=_i5;
			sea._walk(u,1.0/60);
		}
		assert(u.depth);
		sea.leave(1);
		assert(v.deck==0&&v.crew_==2);
		print("NAVIGATION PASS");
		quit();
		return default;
	}
}
}
