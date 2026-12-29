#pragma warning disable
using System;
using System.Linq;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Larger islands and the special places on them: size, open water, free ground, finds and old saves.</summary>
public sealed class TestPlaces : SceneTree
{
	int fails;
	public static TestPlaces New(){var o=new TestPlaces();o._init();return o;}

	void Check(string name,bool ok,string info="")
	{
		print((ok?"PASS  ":"FAIL  ")+name+"   "+info);
		if(!ok)fails++;
	}

	void Sizes(SimChart world)
	{
		double was=0,now=0,widest=0;int plain=0,much=0;bool still=true;
		foreach(Var a in Iter(world.islands)){
			if(a.kind==0||T(a.landmark)){
				if(a.r!=a.r2)still=false;
				continue;
			}
			plain++;was+=a.r2.R;now+=a.r.R;widest=Math.Max(widest,a.r.R);
			if(a.r>a.r2*1.2)much++;
		}
		Check("Islands without a harbour are larger",now>was*1.2&&much>plain*0.6&&widest<=250.01,(was/plain).ToString("0")+" m became "+(now/plain).ToString("0")+" m, "+much+" of "+plain+" by more than a fifth, widest "+widest.ToString("0"));
		Check("Harbours and the nine great islands keep their size",still);
		double tight=999;string where="";
		for(int i=0;i<world.islands.size();i++)for(int j=0;j<i;j++){
			var a=world.islands[i];var b=world.islands[j];
			double gap=a.p.distance_to(b.p).R-SimChart.girth(a.r,a.kind).R-SimChart.girth(b.r,b.kind).R;
			if(gap<tight){tight=gap;where=a.name_.Str+" and "+b.name_.Str;}
		}
		Check("A shipping lane stays open everywhere",tight>=SimChart.CHANNEL-0.5,tight.ToString("0.0")+" m between "+where);
	}

	double Coast(SimChart world,Var p)
	{
		double gap=9999;
		foreach(Var a in Iter(world.islands))gap=Math.Min(gap,p.distance_to(a.p).R-a.r.R);
		return gap;
	}

	// Saved places move with the coast, whatever size sea and islands had when the game was saved.
	void Saves(SimChart world)
	{
		var rng=new System.Random(7);
		int ashore=0,afloat=0,wet=0,dry=0,open=0;
		foreach(var (scale,size) in new[]{(1.0,1),(1.55,2),(1.55,3),(1.95,4)}){
			double ratio=SimBook.SCALE_SEA/scale;
			string before=size<4?"r"+(size-1):"r";
			for(int n=0;n<60;n++){
				var a=world.islands[rng.Next((int)world.islands.size().I)];
				Var dir=Vector2.RIGHT.rotated(rng.NextDouble()*Math.PI*2);
				Var land_=NetVault.carried(world,a.p/ratio+dir*a[before]*(0.1+0.8*rng.NextDouble()),ratio,size);
				if(land_.distance_to(a.p)<a.r*0.92)ashore++;else wet++;
				Var ship=NetVault.carried(world,a.p/ratio+dir*(a[before]+25+30*rng.NextDouble()),ratio,size);
				if(Coast(world,ship)>20)afloat++;else dry++;
				Var far=NetVault.carried(world,Vec2(rng.NextDouble()-0.5,rng.NextDouble()-0.5)*SimBook.EDGE*1.9/ratio,ratio,size);
				if(size<4&&Coast(world,far)<=20)open++;
			}
		}
		Check("Old saves: sailors stay ashore, ships stay afloat",wet==0&&dry<=2,ashore+" ashore, "+wet+" in the water; "+afloat+" ships afloat, "+dry+" too close to land, "+open+" landed from open sea");
		// Fixed spots of the first voyage: the ducks must still swim.
		int stuck=0;
		foreach(Var duck in Iter(SimBook.DUCKS)){
			int isle=(int)world.at(duck.p).I;
			double depth=isle<0?-9:SimChart.land(world.islands[isle],duck.p).R;
			if(depth>-1.2){stuck++;print("      aground: "+duck.name_.Str+" height "+depth.ToString("0.0"));}
		}
		Check("The ducks still swim",stuck==0,"to the first island "+world.islands[1].p.length().R.ToString("0")+" m, its radius "+world.islands[1].r.R.ToString("0"));
	}

	void Lay(SimChart world)
	{
		var kinds=new int[SimPlaces.KINDS];
		int isles=0,places=0,wanted=0,bad=0;long slow=0;string worst="";
		for(int id=1;id<world.islands.size();id+=6){
			var a=world.islands[id];
			if(a.kind==0)continue;
			long t0=Time.get_ticks_msec().I;
			world.ensure(id);
			long t=Time.get_ticks_msec().I-t0;
			if(t>slow){slow=t;worst=a.name_.Str+" r "+a.r.R.ToString("0");}
			isles++;wanted+=SimPlaces.Count(a.r.R);places+=(int)a.places.size().I;
			for(int k=0;k<a.places.size();k++){
				var place=a.places[k];
				int kind=(int)place[0].I;kinds[kind]++;
				double y=SimChart.land(a,place[1]).R;
				bool odd=y<0.2||y>9.5||world.at(place[1])!=id;
				foreach(Var home in Iter(a.homes))if(home[0].distance_to(place[1])<5)odd=true;
				for(int j=0;j<k;j++)if(a.places[j][1].distance_to(place[1])<7||a.places[j][0]==kind)odd=true;
				if(a.nodes_.size()>=100)odd=true;
				// Some side of the place must be open to walk up to it.
				bool open=false;
				for(int s=0;s<12;s++){
					var foot=place[1]+Vector2.RIGHT.rotated(s*Math.PI/6)*3.6;
					if(world.resolve(foot,0.4).distance_to(foot)<0.02&&SimChart.land(a,foot)>0.1)open=true;
				}
				if(odd||!open){bad++;print("      odd: "+SimPlaces.NAMES[kind]+" on "+a.name_.Str+" y "+y.ToString("0.0")+" open "+open);}
			}
		}
		Check("Places find free ground",bad==0&&places>wanted*0.85,places+" of "+wanted+" on "+isles+" islands, "+bad+" odd");
		Check("Every kind of place exists",kinds.All(n=>n>places/20),string.Join(" ",kinds));
		print("      slowest island "+slow+" ms, "+worst);
	}

	void Use()
	{
		var sea=(Var)SimSea.New(1877);
		var u=sea.join(1,"qa-places","Mara",A(1,1,4,0,0,1,0,2));
		sea.finish_build(u.id);
		var done=new bool[SimPlaces.KINDS];
		int problems=0;
		for(int id=1;id<sea.world.islands.size()&&!done.All(x=>x);id+=4){
			var a=sea.world.islands[id];
			if(a.kind==0)continue;
			sea.world.ensure(id);
			for(int k=0;k<a.places.size();k++){
				int kind=(int)a.places[k][0].I;
				if(done[kind])continue;
				Var foot=Nil;
				for(int s=0;s<12&&foot==Nil;s++)foreach(double far in new[]{1.0,2.4,3.4,4.0}){
					var p=a.places[k][1]+Vector2.RIGHT.rotated(s*Math.PI/6)*far;
					if(sea.world.resolve(p,0.4).distance_to(p)>0.02)continue;
					u.p=p;u.y=sea.world.ground(p);u.deck=0;u.wet=false;
					var focus=sea.find_focus(u);
					if(!T(focus.is_empty())&&focus[0]=="place"&&focus[2]==k){foot=p;break;}
				}
				if(foot==Nil){print("      not usable: "+SimPlaces.NAMES[kind]+" on "+a.name_.Str);problems++;continue;}
				done[kind]=true;
				u.life=20;
				double xp=u.d.xp.R;int seen=SimPlaces.Seen(u.d),found=(int)u.d.found.size().I;
				var bag=u.d.bag.duplicate();
				sea.notices.clear();
				u.last_use=-9.0;
				sea.command(1,"interact");
				bool more=false;
				for(int i=0;i<bag.size();i++)if(u.d.bag[i]>bag[i])more=true;
				bool good=kind==SimPlaces.TOWER?u.d.found.size()>found:kind==SimPlaces.SPRING?u.life==SimBook.vitality(u.d):more;
				if(!good||u.d.xp<=xp||SimPlaces.Seen(u.d)!=seen+1){problems++;print("      no effect: "+SimPlaces.NAMES[kind]);}
				// A second time straight away: tower and spring stay open, the rest is empty and does not count twice.
				var again=sea.find_focus(u);
				bool place=!T(again.is_empty())&&again[0]=="place"&&again[2]==k;
				if(place!=(kind==SimPlaces.TOWER||kind==SimPlaces.SPRING)){problems++;print("      wrong after use: "+SimPlaces.NAMES[kind]);}
				double gold=u.d.gold.R;
				SimPlaces.Use((SimSea)sea.O_,u,a,k);
				if(u.d.gold!=gold||SimPlaces.Seen(u.d)!=seen+1){problems++;print("      paid twice: "+SimPlaces.NAMES[kind]);}
			}
		}
		Check("All seven places can be used",problems==0&&done.All(x=>x),problems+" problems");
		var twin=(SimChart)SimChart.New(1877);
		var one=twin.islands[7];twin.ensure(7);sea.world.ensure(7);
		Check("The same map everywhere",hash(one.places)==hash(sea.world.islands[7].places)&&hash(one.nodes_)==hash(sea.world.islands[7].nodes_));
	}

	public Var _init()
	{
		var world=(SimChart)SimChart.New(1877);
		Sizes(world);Saves(world);Lay(world);Use();
		print("PLACES "+(fails==0?"PASS":"FAIL")+" "+fails);
		quit(fails);
		return default;
	}
}
}
