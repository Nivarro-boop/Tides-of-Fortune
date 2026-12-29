#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestExpedition : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var errors=0;

	public TestExpedition()
	{
	}
	public static TestExpedition New(){var o=new TestExpedition();o._init();return o;}

	public Var _init()
	{
		Var total=0;
		foreach(Var key in Iter(A(1877,1,998733,575,4029,100037,51018,1245541))){
			Var sea=(Var)SimSea.New(key);
			Var u=sea.join(1,"tester","Ida",A(1,0,1,0,2,2,1,1));
			sea.finish_build(1);
			Var w=sea.world;
			Var attempted=A();
			foreach(Var i in Iter(w.landmarks)){
				Var a=w.islands[i];
				w.ensure(i);
				Var clear=0;
				foreach(Var dir in Iter(A(Vector2.DOWN,Vector2.LEFT,Vector2.UP,Vector2.RIGHT))){
					u.p=a.p+dir*18.88;
					u.y=w.ground(u.p);
					u.v=Vector2.ZERO;
					u.vy=0;
					u.stamina=100;
					u.on_floor=true;
					for(long _j=0,_je=254;_j<_je;_j++){
						Var j=_j;
						sea.age+=1.0/60;
						sea.set_input(1,-dir,0,0);
						sea._walk(u,1.0/60);
						if(u.p.distance_to(a.p)<3.2)break;
					}
					if(u.p.distance_to(a.p)>6.35||u.y<a.ruin_height+6){
						if(errors<6)print("CLIMB ",key," ",a.name_," ",dir," dist ",u.p.distance_to(a.p)," y ",u.y-a.ruin_height);
						errors+=1;
						continue;
					}
					clear+=1;
					total+=1;
					if(clear==1){
						Var was=u.d.gold;
						Var focus=sea.find_focus(u);
						if(T(focus.is_empty())||focus[0]!="seal"){
							print("NOT AT ALTAR ",a.id," ",focus);
							errors+=1;
							continue;
						}
						sea.command(1,"interact");
						Var payout=u.d.gold-was;
						sea.age+=0.33;
						sea.command(1,"interact");
						if(payout<400||u.d.gold-was!=payout){
							print("PAYMENT ERROR ",a.id);
							errors+=1;
						}
						attempted.append(i);
					}
				}
			}
			if(u.d.seals.size()!=9||u.d.bag[13]!=1||u.d.bag[17]!=1||u.d.bag[12]!=9){
				print("MEDALS ",key," ",u.d.seals," gold ",u.d.gold);
				errors+=1;
			}
		}
		print("EXPEDITION ",(errors==0?((Var)"PASS"):((Var)"FAIL"))," approaches=",total," errors=",errors);
		quit((errors>0?((Var)1):((Var)0)));
		return default;
	}
}
}
