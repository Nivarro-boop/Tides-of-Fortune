#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiInterface : UiSocial
{
	public Var signature=0;
	public Var brain_status=-1;
	public Var check_after=0.0;
	public Var input_block=0.0;

	public UiInterface()
	{
		hooks|=Hook.process;
	}
	public static new UiInterface New()=>new UiInterface();

	public override Var draw_page()
	{
		{
			Var t1_=page;
			if(t1_=="main")_main();
			else if(t1_=="saves")_saves();
			else if(t1_=="archive")ArchivePage();
			else if(t1_=="exit")_exit();
			else if(t1_=="settings")_settings();
			else if(t1_=="editor")_editor();
			else if(t1_=="browser")_browser();
			else if(t1_=="joining")_joining();
			else if(t1_=="fail")_fail();
			else if(t1_=="credits")_credits();
			else if(t1_=="pause")_pause();
			else if(t1_=="help")_help();
			else if(t1_=="inventory")_inventory();
			else if(t1_=="ship")_shipyard();
			else if(t1_=="map")_map();
			else if(t1_=="ledger")_ledger();
			else if(t1_=="quests")_journal();
			else if(t1_=="port")_port();
			else if(t1_=="inn")_inn();
			else if(t1_=="talk")_talk();
			else if(t1_=="crew")_crew();
		}
		signature=_fingerprint();
		check_after=age+0.29;
		return default;
	}

	// Stand der eroberten Schiffe, ohne die Uhr der laufenden Fahrten.
	Var _prize_state()
	{
		Var all=A();
		foreach(Var r in Iter(net.d.get("squad",A())))all.append(A(SimSquad.status(r),r["chief"],r["skill"],r["trips"]));
		foreach(Var r2 in Iter(net.d.get("stolen",A())))all.append(r2["id"]);
		return hash(all);
	}

	public Var _fingerprint()
	{
		if(!T(net)||!T(net.linked)||T(net.d.is_empty())||T(net.info.is_empty())||T(net.view_.is_empty()))return (Var)0;
		{
			Var t2_=page;
			if(t2_=="crew"){
				if(tab==4)return hash(app.chat_log);
				return hash(A(net.d.hands,net.view_.port,net.info.people_,net.info.invite,net.info.ginvite,net.info.trade,net.d.guild,net.d.bag,net.d.gold));
			}
			else if(t2_=="inventory"){
				return hash(A(net.d.prize,net.d.village_,net.d.bag,net.d.hold_,net.d.gear,net.d.skills,net.d.gold,net.d.map_,net.view_.port,net.info.moored_,(tab==3?net.info.prices_:A())));
			}
			else if(t2_=="ship"){
				return hash(A(net.d.get("wharf",0),net.d.get("staff",A()),net.d.get("depot",A()),net.d.get("order",D()),net.d.hold_,net.d.get("yard",D()),net.d.get("build",0),net.d.hull_,net.d.hp,net.d.bag,net.d.gold,net.d.boat,net.d.style,net.d.parts,net.info.moored_,net.view_.port,tab==UiShipyard.CONQUERED?_prize_state():(Var)0));
			}
			else if(t2_=="quests"){
				return hash(A(net.d.quest,net.d.done,net.d.map_,net.view_.port,net.info.board_,net.d.seals,net.d.bag,net.d.get("story",D()),net.d.captains.size(),net.d.get("ducks",0)));
			}
			else if(t2_=="ledger")return hash(A(net.info.rank,net.d.medals,net.d.xp,net.d.towns,net.d.captains,net.d.village_,net.view_.port,net.info.tax));
			else if(t2_=="port"){
				return hash(A(net.view_.port,net.info.moored_,net.info.get("tax",0),net.d.towns,net.d.captains,net.d.village_,net.d.gold,net.d.bag,net.d.hold_,net.d.hands,net.d.get("story",D()),SimBook.stock(net.d,5,net.view_.age),SimBook.stock(net.d,6,net.view_.age)));
			}
			else if(t2_=="map")return hash(A(net.d.quest,net.d.map_,net.view_.@event.get("kind",-1)));
			else if(t2_=="talk"){
				return hash(A(app.options.mic,app.parley.last,net.d.get("favors",D()),net.d.get("friends",D()),net.d.get("beacons",D()),net.d.bag));
			}
			else if(t2_=="inn"){
				return hash(A(net.view_.port,net.d.gold,net.d.get("story",D()),net.d.bag[19],net.d.captains.size(),net.d.seals.size(),roundi(net.view_.get("hunger",100.0)/4.0)));
			}
		}
		return (Var)0;
	}

	public override Var _process(Var dt)
	{
		age+=dt;
		if(T(app.stage)&&T(is_instance_valid(app.stage))&&T(app.stage.actors)){
			{Var t3_=app.stage.actors.people_;t3_.busy_=(T(is_open())&&page=="talk"?app.parley.i:((Var)(-1)));}
			if(T(app.stage.room)){{Var t4_=app.stage.room;t4_.busy_=app.stage.actors.people_.busy_;}}
		}
		if(T(app.parley)&&T(app.parley.open())&&page!="talk")app.parley.end();
		if(T(is_open())&&page=="talk")talk_tick();
		if(!T(is_open()))return default;
		if(page=="browser"&&T(finder.loading)){
			finder.poll();
			if(T(finder.dirty)){
				finder.dirty=false;
				refresh();
			}
		}
		if(page=="joining"&&T(cards.has("status"))&&T(is_instance_valid(cards.status_))){{Var t5_=cards.status_;t5_.text=app.progress_text();}}
		if(page=="settings"&&tab==6&&T(is_instance_valid(cards.get("brain")))){
			{Var t6_=cards.brain;t6_.text=_brain_text();}
			if(app.parley.mind.status_!=brain_status){
				brain_status=app.parley.mind.status_;
				refresh();
			}
		}
		if(page=="settings"&&tab==5&&T(is_instance_valid(cards.get("update_status")))){{Var t7_=cards.update_status;t7_.text=app.updates.description();}}
		if(!T(net)||!T(net.linked)||age<check_after||modal!="")return default;
		if(T(wallet_label)&&T(is_instance_valid(wallet_label))&&!T(net.d.is_empty()))wallet_label.text=str(net.d.gold)+" Gold";
		if(T(pending_action)&&age>pending_action){
			check_after=age+0.08;
			pending_action=0.0;
		}
		else {check_after=age+0.28;}
		// Kein Neuaufbau, solange ein Knopf gedrückt gehalten wird: Drücken auf dem alten und Loslassen auf dem
		// neuen Knopf ginge als Klick verloren (z. B. wenn sich ein Marktpreis gerade ändert).
		if(age<press_hold)return default;
		if(old_hash==net.info_version&&page!="crew")return default;
		old_hash=net.info_version;
		if(_fingerprint()!=signature)refresh();
		return default;
	}
}
}
