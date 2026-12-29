#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class TestArchipelago : SceneTree
{
	public static Var B=>script(typeof(SimBook));
	public Var bad=A();
	public Var count=0;

	public TestArchipelago()
	{
	}
	public static TestArchipelago New()=>new TestArchipelago();

	public Var check(Var ok,Var label)
	{
		count+=1;
		if(!T(ok)){
			bad.append(label);
			if(bad.size()<=8)print("FAIL ",label);
		}
		return default;
	}

	public override Var _initialize()
	{
		for(long _h=0,_he=6;_h<_he;_h++){
			Var h=_h;
			check(ArtAtelier.parts.has(((Var)("Carvel%d"))%h),"hull");
		}
		for(long _i=0,_ie=12;_i<_ie;_i++){
			Var i=_i;
			check(ArtAtelier.parts.has(((Var)("Mariner%02d"))%i),"joint");
		}
		foreach(Var part in Iter(A("Tricorn","Tidecaller","Northstar")))check(ArtAtelier.parts[part].size()>=4,part);
		Var sea=(Var)SimSea.New(1877);
		Var u=sea.join(1,"qa-village","Mara",A(1,1,4,0,0,1,0,2));
		Var v=sea.join(2,"qa-friend","Robin",A(1,2,3,1,3,1,0,2));
		Var world=sea.world;
		Var q=u.d.quest.duplicate();
		foreach(Var id in Iter(world.ports)){
			world.ensure(id);
			Var a=world.islands[id];
			Var gold=u.d.gold;
			foreach(Var i2 in Iter(A(1,0,1,2,2))){
				Var p=SimBook.doorstep(a,i2);
				u.p=world.resolve(p);
				u.y=world.ground(u.p);
				Var ctx=sea.find_focus(u);
				check(ctx.size()==3&&ctx[0]=="neighbor"&&ctx[2]==i2&&u.y>0,((Var)("neighbor %d %d %s"))%A(id,i2,str(ctx)));
				sea.age+=0.4;
				sea.command(1,"interact");
			}
			check(SimBook.errand(u.d,id)==3&&u.d.gold==gold+65,((Var)("reward %d"))%id);
		}
		check(u.d.quest==q&&T(v.d.beacons.is_empty()),"isolated errands");
		u.p=world.spawn(0);
		u.y=world.ground(u.p);
		sea.command(1,"northstar");
		Var state=NetWire.unpack(NetWire.pack(NetWire.local_state(sea,u)),1);
		check(T(state.me_.handgun)&&!T(state.players[2].handgun),"network weapon");
		sea.attack(u);
		check(u.act==0,"safe zone");
		u.p=world.islands[1].p;
		u.y=world.ground(u.p);
		u.attack_=0.0;
		Var victim=sea._spawn(0,u.p+Vector2.UP*8.0,1,1);
		Var behind=sea._spawn(0,u.p+Vector2.DOWN*3.0,1,1);
		sea.attack(u);
		check(victim.life==victim.max_life-34&&behind.life==behind.max_life,"aim");
		sea.attack(u);
		check(victim.life==victim.max_life-34,"cooldown");
		u.attack_=0.0;
		victim.p=u.p+Vector2.UP*40.0;
		sea.attack(u);
		check(victim.life==victim.max_life-34,"range");
		sea.command(1,"northstar");
		check(!T(u.handgun),"stow");
		print("ARCHIPELAGO ",count," checks, failures ",bad.size());
		quit(toint(!T(bad.is_empty())));
		return default;
	}
}
}
