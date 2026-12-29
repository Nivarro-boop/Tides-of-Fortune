using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
    // Drive the same helm, anchor, landing, quest and port commands as the client.
    // No position changes, time skips, gifts or collisions disabled.
    public sealed class TestPassages : SceneTree
    {
        Var sea, player, boat;
        int checks, failures, worldKey;
        double dt;

        public static TestPassages New() => new TestPassages();

        bool Check(bool ok,string what)
        {
            checks++;
            if (!ok){
                failures++;
                print("FAIL key ",worldKey," ",what,"  boat=",boat.p," player=",player.p,
                      " chest=",sea.world.islands[1].cache," flock=",player.d.ducks);
            }
            return ok;
        }

        void Tick(Var direction, long flags = SimSea.COMFORT)
        {
            sea.set_input(1,direction,0.0,flags);
            sea.update(dt);
            sea.notices.clear();
            sea.pulses.clear();
        }

        void Sail(Var goal,bool outbound)
        {
            Var pilot=(Var)SimPilot.New();
            pilot.start(sea.world,boat,goal);
            for(int i=0; i*dt<110; i++){
                var view=D("p",boat.p,"rig",D("omega",boat.body.omega),"winch",boat.winch,"yaw",boat.yaw,
                    "sail",boat.sail_,"line",boat.line_,"anchor",boat.anchor,"speed",boat.speed);
                Var input=pilot.input(sea.world,view,player.d.hull_,dt);
                if(!T(pilot.active_)){
                    if(!T(boat.anchor)&&!T(boat.line_))sea.command(1,"anchor");
                    break;
                }
                Tick(input);
                if(outbound&&player.d.ducks!=0&&player.d.ducks!=SimBook.FLOCK&&
                   SimBook.nearest_duck(boat.p,player.d.ducks,SimBook.WHISTLE_RANGE)>=0)
                    sea.command(1,"whistle");
            }
            for(int i=0; i*dt<3.3; i++)Tick(Vector2.ZERO);
            Check(T(boat.anchor)&&!T(pilot.active_)&&T(pilot.reason.begins_with("Ziel")),
                (outbound?"outbound":"return")+" pilot "+pilot.reason.Str);
        }

        void Passage(int seed,int fps,double wind)
        {
            worldKey=seed;
            dt=1.0/fps;
            sea=(Var)SimSea.New(seed);
            sea.relaxed=true;
            sea.next_weather=1e9;
            player=sea.join(1,"passage","Mara",A(1,1,4,0,0,1,0,2));
            boat=sea.fleet[1];
            sea.wind=wind;
            sea.target_wind=wind;
            sea.command(1,"launch_help");
            sea.command(1,"helm");
            Check(T(player.helm_),"launch and helm");
            for(int i=0;i<fps;i++)Tick(Vector2.ZERO);
            Sail(UiNavigation.marker(sea.world,player.d.quest,boat.p),true);
            Var chest=sea.world.islands[1].cache;
            Var distance=chest.distance_to(boat.p);
            Check(player.d.ducks==SimBook.FLOCK,"all companions on normal route");
            Check(distance<=41,"return to boat within range");
            sea.command(1,"land");
            Check(player.deck==0,"land");
            for(int i=0;i<fps*16&&player.p.distance_to(chest)>1.5;i++)
                Tick(player.p.direction_to(chest),SimSea.RUN);
            sea.command(1,"interact");
            if(!Check(player.d.quest.now==1,"treasure accessible on foot"))return;
            Check(T(SimBook.intro_return(player.d,player.p,boat)),"treasure to helm");
            sea.command(1,"helm");
            if(!Check(T(player.helm_),"board"))return;
            Sail(UiNavigation.marker(sea.world,player.d.quest,boat.p),false);
            Check(T(sea.moored(player)),"docked");
            sea.command(1,"deliver");
            Check(player.d.done==1&&T(player.d.quest.is_empty()),"payout");
            var gold=player.d.gold;
            sea.command(1,"deliver");
            Check(player.d.gold==gold&&player.d.done==1,"reward paid only once");
            print("TRIP key ",seed," fps ",fps," seconds ",sea.age," landing ",distance," home ",boat.p.distance_to(sea.world.dock(0))," gold ",gold);
        }

        public override Var _initialize()
        {
            int[] seeds={1877,1,42,1488,23809,10001,789,65535,246810,22222,999999,8675309};
            int[] fps={60,30,50,45};
            for(int i=0;i<seeds.Length;i++)
                Passage(seeds[i],fps[i%4],i*System.Math.PI/6);
            print("PASSAGES ",checks," checks, ",failures," failures");
            quit(failures>0?1:0);
            return default;
        }
    }
}
