#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestRegions : SceneTree
{
	public static Var B=>script(typeof(SimBook));

	public TestRegions()
	{
	}
	public static TestRegions New(){var o=new TestRegions();o._init();return o;}

	public Var _init()
	{
		Var errors=0;
		Var large=0;
		foreach(Var key in Iter(A(1877,1,1776,999999,-65471,4029,100037,51018))){
			Var chart=(Var)SimChart.New(key);
			Var fails=0;
			foreach(Var a in Iter(chart.islands)){
				if(a.r>130)large+=1;
				Var chosen=chart.at(a.wreck);
				if(a.wreck.abs().x>SimBook.EDGE-12||a.wreck.abs().y>SimBook.EDGE-12||chosen!=a.id){
					if(fails<3){
						print("wreck ",key," ",a.id," ",a.p," r=",a.r," wreck=",a.wreck," gap=",a.wreck.distance_to(a.p)-a.r," nearest island ",chosen," ",chart.islands[chosen].p," r=",chart.islands[chosen].r);
					}
					fails+=1;
				}
				if(chart.at(a.cache)!=a.id||chart.floor_y(a.cache)<0.0){
					if(fails<3)print("cache ",key," ",a.id);
					fails+=1;
				}
				if(a.kind==0&&(chart.ground(chart.spawn(a.id))<0.7||chart.floor_y(chart.dock(a.id)+Vec2(5,0))>(-1.02))){
					if(fails<3)print("port ",key," ",a.id);
					fails+=1;
				}
				for(long _i=0,_ie=12;_i<_ie;_i++){
					Var i=_i;
					Var p=a.wreck+Vector2.RIGHT.rotated(i*TAU/12)*7.1;
					if(chart.at(p)!=a.id||chart.floor_y(p)>(-2.0)){
						if(fails<3)print("diving ",key," ",a.id," ",p," h=",chart.floor_y(p)," by ",chart.at(p));
						fails+=1;
					}
				}
			}
			print("Seed ",key," issues ",fails);
			errors+=fails;
		}
		Var sea=(Var)SimSea.New();
		Var u=sea.join(1,"player","Ada",A(1,0,1,0,0,0,1,1));
		sea.finish_build(1);
		for(long _i2=-1,_i2e=2;_i2<_i2e;_i2+=2){
			Var i2=_i2;
			for(long _j=-1,_je=2;_j<_je;_j+=2){
				Var j=_j;
				Var p2=Vec2(i2*6910.832,j*6911.659);
				u.p=p2;
				{Var t1_=sea.fleet[1];t1_.p=p2;}
				Var frame=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
				if(T(frame.is_empty())||frame.me_.p.distance_to(p2)>0.01||(frame.ships[1].p).distance_to(p2)>0.01||sea.world.resolve(p2).distance_to(p2)>0.05){
					errors+=1;
				}
			}
		}
		print("Large islands=",large," REGION ",(errors==0?((Var)"PASS"):((Var)"FAIL")),", errors=",errors);
		quit((errors>0?((Var)1):((Var)0)));
		return default;
	}
}
}
