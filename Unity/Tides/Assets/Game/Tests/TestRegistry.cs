#pragma warning disable
using TidesRuntime;
namespace Tides
{
public static class TestRegistry
{
	public static void Load()
	{
		Classes.Add(typeof(TestAimAssist),"test/aim_assist",a=>{switch(a.Length){case 0:return TestAimAssist.New();}return default;});
		Classes.Add(typeof(TestArchipelago),"test/archipelago",a=>{switch(a.Length){case 0:return TestArchipelago.New();}return default;});
		Classes.Add(typeof(TestArchipelagoView),"test/archipelago_view",a=>{switch(a.Length){case 0:return TestArchipelagoView.New();}return default;});
		Classes.Add(typeof(TestBeauty),"test/beauty",a=>{switch(a.Length){case 0:return TestBeauty.New();}return default;});
		Classes.Add(typeof(TestBigyard),"test/bigyard",a=>{switch(a.Length){case 0:return TestBigyard.New();}return default;});
		Classes.Add(typeof(TestBigyardshots),"test/bigyardshots",a=>{switch(a.Length){case 0:return TestBigyardshots.New();}return default;});
		Classes.Add(typeof(TestBoarding),"test/boarding",a=>{switch(a.Length){case 0:return TestBoarding.New();}return default;});
		Classes.Add(typeof(TestSquadshots),"test/squadshots",a=>TestSquadshots.New());
		Classes.Add(typeof(TestSquad),"test/squad",a=>TestSquad.New());
		Classes.Add(typeof(TestBosses),"test/bosses",a=>{switch(a.Length){case 0:return TestBosses.New();}return default;});
		Classes.Add(typeof(TestBossshots),"test/bossshots",a=>{switch(a.Length){case 0:return TestBossshots.New();}return default;});
		Classes.Add(typeof(TestCaptain),"test/captain",a=>{switch(a.Length){case 0:return TestCaptain.New();}return default;});
		Classes.Add(typeof(TestCollision),"test/collision",a=>{switch(a.Length){case 0:return TestCollision.New();}return default;});
		Classes.Add(typeof(TestComfort),"test/comfort",a=>{switch(a.Length){case 0:return TestComfort.New();}return default;});
		Classes.Add(typeof(TestConquest),"test/conquest",a=>{switch(a.Length){case 0:return TestConquest.New();}return default;});
		Classes.Add(typeof(TestContracts),"test/contracts",a=>{switch(a.Length){case 0:return TestContracts.New();}return default;});
		Classes.Add(typeof(TestCourse),"test/course",a=>{switch(a.Length){case 0:return TestCourse.New();}return default;});
		Classes.Add(typeof(TestDepartures),"test/departures",a=>{switch(a.Length){case 0:return TestDepartures.New();}return default;});
		Classes.Add(typeof(TestDiagnose),"test/diagnose",a=>{switch(a.Length){case 0:return TestDiagnose.New();}return default;});
		Classes.Add(typeof(TestDisplay),"test/display",a=>{switch(a.Length){case 0:return TestDisplay.New();}return default;});
		Classes.Add(typeof(TestPassages),"test/passages",a=>TestPassages.New());
		Classes.Add(typeof(TestEasy),"test/easy",a=>{switch(a.Length){case 0:return TestEasy.New();}return default;});
		Classes.Add(typeof(TestEncounters),"test/encounters",a=>{switch(a.Length){case 0:return TestEncounters.New();}return default;});
		Classes.Add(typeof(TestExpansion),"test/expansion",a=>{switch(a.Length){case 0:return TestExpansion.New();}return default;});
		Classes.Add(typeof(TestExpedition),"test/expedition",a=>{switch(a.Length){case 0:return TestExpedition.New();}return default;});
		Classes.Add(typeof(TestFigures),"test/figures",a=>TestFigures.New());
		Classes.Add(typeof(TestFirstTrip),"test/first_trip",a=>{switch(a.Length){case 0:return TestFirstTrip.New();}return default;});
		Classes.Add(typeof(TestGrounding),"test/grounding",a=>{switch(a.Length){case 0:return TestGrounding.New();}return default;});
		Classes.Add(typeof(TestGunnery),"test/gunnery",a=>{switch(a.Length){case 0:return TestGunnery.New();}return default;});
		Classes.Add(typeof(TestGunshots),"test/gunshots",a=>{switch(a.Length){case 0:return TestGunshots.New();}return default;});
		Classes.Add(typeof(TestHarbor),"test/harbor",a=>{switch(a.Length){case 0:return TestHarbor.New();}return default;});
		Classes.Add(typeof(TestGestures),"test/gestures",a=>{switch(a.Length){case 0:return TestGestures.New();}return default;});
		Classes.Add(typeof(TestHarborView),"test/harbor_view",a=>{switch(a.Length){case 0:return TestHarborView.New();}return default;});
		Classes.Add(typeof(TestInnshots),"test/innshots",a=>{switch(a.Length){case 0:return TestInnshots.New();}return default;});
		Classes.Add(typeof(TestHarbours),"test/harbours",a=>{switch(a.Length){case 0:return TestHarbours.New();}return default;});
		Classes.Add(typeof(TestHarbourshots),"test/harbourshots",a=>{switch(a.Length){case 0:return TestHarbourshots.New();}return default;});
		Classes.Add(typeof(TestWharf),"test/wharf",a=>{switch(a.Length){case 0:return TestWharf.New();}return default;});
		Classes.Add(typeof(TestWharfshots),"test/wharfshots",a=>{switch(a.Length){case 0:return TestWharfshots.New();}return default;});
		Classes.Add(typeof(TestInputs),"test/inputs",a=>{switch(a.Length){case 0:return TestInputs.New();}return default;});
		Classes.Add(typeof(TestLighting),"test/lighting",a=>{switch(a.Length){case 0:return TestLighting.New();}return default;});
		Classes.Add(typeof(TestLoop),"test/loop",a=>{switch(a.Length){case 0:return TestLoop.New();}return default;});
		Classes.Add(typeof(TestMending),"test/mending",a=>{switch(a.Length){case 0:return TestMending.New();}return default;});
		Classes.Add(typeof(TestMenus),"test/menus",a=>{switch(a.Length){case 0:return TestMenus.New();}return default;});
		Classes.Add(typeof(TestNavigation),"test/navigation",a=>{switch(a.Length){case 0:return TestNavigation.New();}return default;});
		Classes.Add(typeof(TestNetCampaign),"test/net_campaign",a=>{switch(a.Length){case 0:return TestNetCampaign.New();}return default;});
		Classes.Add(typeof(TestNetClient),"test/net_client",a=>{switch(a.Length){case 0:return TestNetClient.New();}return default;});
		Classes.Add(typeof(TestNetSail),"test/net_sail",a=>{switch(a.Length){case 0:return TestNetSail.New();}return default;});
		Classes.Add(typeof(TestNetSail_Proxy),"test/net_sail",a=>{switch(a.Length){case 0:return TestNetSail_Proxy.New();}return default;});
		Classes.Add(typeof(TestNetswim),"test/netswim",a=>{switch(a.Length){case 0:return TestNetswim.New();}return default;});
		Classes.Add(typeof(TestPlaytest),"test/playtest",a=>{switch(a.Length){case 0:return TestPlaytest.New();}return default;});
		Classes.Add(typeof(TestPolar),"test/polar",a=>{switch(a.Length){case 0:return TestPolar.New();}return default;});
		Classes.Add(typeof(TestRegions),"test/regions",a=>{switch(a.Length){case 0:return TestRegions.New();}return default;});
		Classes.Add(typeof(TestRoomshots),"test/roomshots",a=>{switch(a.Length){case 0:return TestRoomshots.New();}return default;});
		Classes.Add(typeof(TestRuntime),"test/runtime",a=>{switch(a.Length){case 0:return TestRuntime.New();}return default;});
		Classes.Add(typeof(TestSafeSaves),"test/safe_saves",a=>TestSafeSaves.New());
		Classes.Add(typeof(TestSaga),"test/saga",a=>{switch(a.Length){case 0:return TestSaga.New();}return default;});
		Classes.Add(typeof(TestSagashots),"test/sagashots",a=>{switch(a.Length){case 0:return TestSagashots.New();}return default;});
		Classes.Add(typeof(TestSailBench),"test/sail_bench",a=>{switch(a.Length){case 0:return TestSailBench.New();}return default;});
		Classes.Add(typeof(TestSailing),"test/sailing",a=>{switch(a.Length){case 0:return TestSailing.New();}return default;});
		Classes.Add(typeof(TestSailshots),"test/sailshots",a=>{switch(a.Length){case 0:return TestSailshots.New();}return default;});
		Classes.Add(typeof(TestServer),"test/server",a=>{switch(a.Length){case 0:return TestServer.New();}return default;});
		Classes.Add(typeof(TestShipyard),"test/shipyard",a=>{switch(a.Length){case 0:return TestShipyard.New();}return default;});
		Classes.Add(typeof(TestStreets),"test/streets",a=>{switch(a.Length){case 0:return TestStreets.New();}return default;});
		Classes.Add(typeof(TestOrders),"test/orders",a=>{switch(a.Length){case 0:return TestOrders.New();}return default;});
		Classes.Add(typeof(TestPlaces),"test/places",a=>{switch(a.Length){case 0:return TestPlaces.New();}return default;});
		Classes.Add(typeof(TestPlaceshots),"test/placeshots",a=>{switch(a.Length){case 0:return TestPlaceshots.New();}return default;});
		Classes.Add(typeof(TestCalls),"test/calls",a=>{switch(a.Length){case 0:return TestCalls.New();}return default;});
		Classes.Add(typeof(TestSwell),"test/swell",a=>{switch(a.Length){case 0:return TestSwell.New();}return default;});
		Classes.Add(typeof(TestSwimming),"test/swimming",a=>{switch(a.Length){case 0:return TestSwimming.New();}return default;});
		Classes.Add(typeof(TestSwimshots),"test/swimshots",a=>{switch(a.Length){case 0:return TestSwimshots.New();}return default;});
		Classes.Add(typeof(TestTaproom),"test/taproom",a=>{switch(a.Length){case 0:return TestTaproom.New();}return default;});
		Classes.Add(typeof(TestTavern),"test/tavern",a=>{switch(a.Length){case 0:return TestTavern.New();}return default;});
		Classes.Add(typeof(TestTerrain),"test/terrain",a=>{switch(a.Length){case 0:return TestTerrain.New();}return default;});
		Classes.Add(typeof(TestTownshots),"test/townshots",a=>{switch(a.Length){case 0:return TestTownshots.New();}return default;});
		Classes.Add(typeof(TestTrials),"test/trials",a=>{switch(a.Length){case 0:return TestTrials.New();}return default;});
		Classes.Add(typeof(TestTurn),"test/turn",a=>{switch(a.Length){case 0:return TestTurn.New();}return default;});
		Classes.Add(typeof(TestUpdates),"test/updates",a=>{switch(a.Length){case 0:return TestUpdates.New();}return default;});
		Classes.Add(typeof(TestUpdates_Simulated),"test/updates",a=>{switch(a.Length){case 0:return TestUpdates_Simulated.New();}return default;});
		Classes.Add(typeof(TestVillagers),"test/villagers",a=>{switch(a.Length){case 0:return TestVillagers.New();}return default;});
		Classes.Add(typeof(TestVoicebox),"test/voicebox",a=>{switch(a.Length){case 0:return TestVoicebox.New();}return default;});
		Classes.Add(typeof(TestVoyages),"test/voyages",a=>{switch(a.Length){case 0:return TestVoyages.New();}return default;});
		Classes.Add(typeof(TestVisual),"test/visual",a=>{switch(a.Length){case 0:return TestVisual.New();}return default;});
		Classes.Add(typeof(TestYardshots),"test/yardshots",a=>{switch(a.Length){case 0:return TestYardshots.New();}return default;});
	}
}
}
