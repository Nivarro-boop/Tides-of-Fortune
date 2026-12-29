#pragma warning disable
using TidesRuntime;
namespace Tides
{
public static class Registry
{
	public static void Load()
	{
		Classes.Add(typeof(ArtArms),nameof(ArtArms),a=>{switch(a.Length){case 0:return ArtArms.New();}return default;});
		Classes.Add(typeof(ArtAtelier),nameof(ArtAtelier),a=>{switch(a.Length){case 0:return ArtAtelier.New();}return default;});
		Classes.Add(typeof(ArtBiomes),nameof(ArtBiomes),a=>{switch(a.Length){case 0:return ArtBiomes.New();}return default;});
		Classes.Add(typeof(ArtCostume),nameof(ArtCostume),a=>{switch(a.Length){case 0:return ArtCostume.New();}return default;});
		Classes.Add(typeof(ArtFauna),nameof(ArtFauna),a=>{switch(a.Length){case 0:return ArtFauna.New();}return default;});
		Classes.Add(typeof(ArtFolk),nameof(ArtFolk),a=>{switch(a.Length){case 0:return ArtFolk.New();}return default;});
		Classes.Add(typeof(ArtForge),nameof(ArtForge),a=>{switch(a.Length){case 0:return ArtForge.New();}return default;});
		Classes.Add(typeof(ArtGarden),nameof(ArtGarden),a=>{switch(a.Length){case 0:return ArtGarden.New();}return default;});
		Classes.Add(typeof(ArtHarbor),nameof(ArtHarbor),a=>{switch(a.Length){case 0:return ArtHarbor.New();}return default;});
		Classes.Add(typeof(ArtInn),nameof(ArtInn),a=>{switch(a.Length){case 0:return ArtInn.New();}return default;});
		Classes.Add(typeof(ArtLandmarks),nameof(ArtLandmarks),a=>{switch(a.Length){case 1:return ArtLandmarks.New(a[0]);}return default;});
		Classes.Add(typeof(ArtMatter),nameof(ArtMatter),a=>{switch(a.Length){case 0:return ArtMatter.New();}return default;});
		Classes.Add(typeof(ArtSailor),nameof(ArtSailor),a=>{switch(a.Length){case 0:return ArtSailor.New();}return default;});
		Classes.Add(typeof(ArtSettlement),nameof(ArtSettlement),a=>{switch(a.Length){case 0:return ArtSettlement.New();}return default;});
		Classes.Add(typeof(ArtShip),nameof(ArtShip),a=>{switch(a.Length){case 2:return ArtShip.New(a[0],a[1]);case 3:return ArtShip.New(a[0],a[1],a[2]);case 4:return ArtShip.New(a[0],a[1],a[2],a[3]);}return default;});
		Classes.Add(typeof(ArtStudio),nameof(ArtStudio),a=>{switch(a.Length){case 0:return ArtStudio.New();}return default;});
		Classes.Add(typeof(ArtTailor),nameof(ArtTailor),a=>{switch(a.Length){case 0:return ArtTailor.New();}return default;});
		Classes.Add(typeof(ArtTreasure),nameof(ArtTreasure),a=>{switch(a.Length){case 0:return ArtTreasure.New();}return default;});
		Classes.Add(typeof(ArtWorks),nameof(ArtWorks),a=>{switch(a.Length){case 1:return ArtWorks.New(a[0]);}return default;});
		Classes.Add(typeof(GameBenchmark),nameof(GameBenchmark),a=>{switch(a.Length){case 0:return GameBenchmark.New();}return default;});
		Classes.Add(typeof(GameClient),nameof(GameClient),a=>{switch(a.Length){case 0:return GameClient.New();}return default;});
		Classes.Add(typeof(GameMain),nameof(GameMain),a=>{switch(a.Length){case 0:return GameMain.New();}return default;});
		Classes.Add(typeof(NetChannel),nameof(NetChannel),a=>{switch(a.Length){case 0:return NetChannel.New();}return default;});
		Classes.Add(typeof(NetFinder),nameof(NetFinder),a=>{switch(a.Length){case 0:return NetFinder.New();}return default;});
		Classes.Add(typeof(NetServer),nameof(NetServer),a=>{switch(a.Length){case 0:return NetServer.New();}return default;});
		Classes.Add(typeof(NetVault),nameof(NetVault),a=>{switch(a.Length){case 1:return NetVault.New(a[0]);}return default;});
		Classes.Add(typeof(NetWire),nameof(NetWire),a=>{switch(a.Length){case 0:return NetWire.New();}return default;});
		Classes.Add(typeof(SimBattle),nameof(SimBattle),a=>{switch(a.Length){case 0:return SimBattle.New();}return default;});
		Classes.Add(typeof(SimBook),nameof(SimBook),a=>{switch(a.Length){case 0:return SimBook.New();}return default;});
		Classes.Add(typeof(SimChart),nameof(SimChart),a=>{switch(a.Length){case 0:return SimChart.New();case 1:return SimChart.New(a[0]);case 2:return SimChart.New(a[0],a[1]);}return default;});
		Classes.Add(typeof(SimFolk),nameof(SimFolk),a=>{switch(a.Length){case 0:return SimFolk.New();}return default;});
		Classes.Add(typeof(SimGossip),nameof(SimGossip),a=>{switch(a.Length){case 0:return SimGossip.New();}return default;});
		Classes.Add(typeof(SimPilot),nameof(SimPilot),a=>{switch(a.Length){case 0:return SimPilot.New();}return default;});
		Classes.Add(typeof(SimPorts),nameof(SimPorts),a=>{switch(a.Length){case 0:return SimPorts.New();}return default;});
		Classes.Add(typeof(SimRigProfile),nameof(SimRigProfile),a=>{switch(a.Length){case 0:return SimRigProfile.New();}return default;});
		Classes.Add(typeof(SimSailing),nameof(SimSailing),a=>{switch(a.Length){case 1:return SimSailing.New(a[0]);}return default;});
		Classes.Add(typeof(SimSchool),nameof(SimSchool),a=>{switch(a.Length){case 0:return SimSchool.New();}return default;});
		Classes.Add(typeof(SimSea),nameof(SimSea),a=>{switch(a.Length){case 0:return SimSea.New();case 1:return SimSea.New(a[0]);}return default;});
		Classes.Add(typeof(SimTaproom),nameof(SimTaproom),a=>{switch(a.Length){case 0:return SimTaproom.New();}return default;});
		Classes.Add(typeof(SimTavern),nameof(SimTavern),a=>{switch(a.Length){case 0:return SimTavern.New();}return default;});
		Classes.Add(typeof(SimSaga),nameof(SimSaga),a=>{switch(a.Length){case 0:return SimSaga.New();}return default;});
		Classes.Add(typeof(SimWharf),nameof(SimWharf),a=>{switch(a.Length){case 0:return SimWharf.New();}return default;});
		Classes.Add(typeof(SimSquad),nameof(SimSquad),a=>{switch(a.Length){case 0:return SimSquad.New();}return default;});
		Classes.Add(typeof(SimStaff),nameof(SimStaff),a=>{switch(a.Length){case 0:return SimStaff.New();}return default;});
		Classes.Add(typeof(SimTale),nameof(SimTale),a=>{switch(a.Length){case 0:return SimTale.New();}return default;});
		Classes.Add(typeof(SimVoyage),nameof(SimVoyage),a=>{switch(a.Length){case 0:return SimVoyage.New();}return default;});
		Classes.Add(typeof(GameSound),nameof(GameSound),a=>{switch(a.Length){case 0:return GameSound.New();}return default;});
		Classes.Add(typeof(UiAtlas),nameof(UiAtlas),a=>{switch(a.Length){case 0:return UiAtlas.New();}return default;});
		Classes.Add(typeof(UiBag),nameof(UiBag),a=>{switch(a.Length){case 0:return UiBag.New();}return default;});
		Classes.Add(typeof(UiButton),nameof(UiButton),a=>{switch(a.Length){case 0:return UiButton.New();}return default;});
		Classes.Add(typeof(UiEmblem),nameof(UiEmblem),a=>{switch(a.Length){case 0:return UiEmblem.New();}return default;});
		Classes.Add(typeof(UiHome),nameof(UiHome),a=>{switch(a.Length){case 0:return UiHome.New();}return default;});
		Classes.Add(typeof(UiHud),nameof(UiHud),a=>{switch(a.Length){case 0:return UiHud.New();}return default;});
		Classes.Add(typeof(UiHud_Layer),nameof(UiHud_Layer),a=>{switch(a.Length){case 0:return UiHud_Layer.New();}return default;});
		Classes.Add(typeof(UiInk),nameof(UiInk),a=>{switch(a.Length){case 0:return UiInk.New();}return default;});
		Classes.Add(typeof(UiInterface),nameof(UiInterface),a=>{switch(a.Length){case 0:return UiInterface.New();}return default;});
		Classes.Add(typeof(UiJournal),nameof(UiJournal),a=>{switch(a.Length){case 0:return UiJournal.New();}return default;});
		Classes.Add(typeof(UiNavigation),nameof(UiNavigation),a=>{switch(a.Length){case 0:return UiNavigation.New();}return default;});
		Classes.Add(typeof(UiPreview),nameof(UiPreview),a=>{switch(a.Length){case 0:return UiPreview.New();}return default;});
		Classes.Add(typeof(UiShell),nameof(UiShell),a=>{switch(a.Length){case 0:return UiShell.New();}return default;});
		Classes.Add(typeof(UiShipyard),nameof(UiShipyard),a=>{switch(a.Length){case 0:return UiShipyard.New();}return default;});
		Classes.Add(typeof(UiSocial),nameof(UiSocial),a=>{switch(a.Length){case 0:return UiSocial.New();}return default;});
		Classes.Add(typeof(UiSurface),nameof(UiSurface),a=>{switch(a.Length){case 0:return UiSurface.New();}return default;});
		Classes.Add(typeof(UiTalk),nameof(UiTalk),a=>{switch(a.Length){case 0:return UiTalk.New();}return default;});
		Classes.Add(typeof(UiWatch),nameof(UiWatch),a=>UiWatch.New());
		Classes.Add(typeof(UiToast),nameof(UiToast),a=>{switch(a.Length){case 0:return UiToast.New();}return default;});
		Classes.Add(typeof(UiTale),nameof(UiTale),a=>{switch(a.Length){case 0:return UiTale.New();}return default;});
		Classes.Add(typeof(GameUpdateKey),nameof(GameUpdateKey),a=>{switch(a.Length){case 0:return GameUpdateKey.New();}return default;});
		Classes.Add(typeof(GameUpdates),nameof(GameUpdates),a=>{switch(a.Length){case 0:return GameUpdates.New();}return default;});
		Classes.Add(typeof(VoiceMind),nameof(VoiceMind),a=>{switch(a.Length){case 0:return VoiceMind.New();}return default;});
		Classes.Add(typeof(VoiceMind_Line),nameof(VoiceMind_Line),a=>{switch(a.Length){case 0:return VoiceMind_Line.New();}return default;});
		Classes.Add(typeof(VoiceParley),nameof(VoiceParley),a=>{switch(a.Length){case 0:return VoiceParley.New();}return default;});
		Classes.Add(typeof(VoiceVoice),nameof(VoiceVoice),a=>{switch(a.Length){case 0:return VoiceVoice.New();}return default;});
		Classes.Add(typeof(VoiceWits),nameof(VoiceWits),a=>{switch(a.Length){case 0:return VoiceWits.New();}return default;});
		Classes.Add(typeof(WorldActors),nameof(WorldActors),a=>{switch(a.Length){case 0:return WorldActors.New();}return default;});
		Classes.Add(typeof(WorldCamera),nameof(WorldCamera),a=>{switch(a.Length){case 0:return WorldCamera.New();}return default;});
		Classes.Add(typeof(WorldChunk),nameof(WorldChunk),a=>{switch(a.Length){case 3:return WorldChunk.New(a[0],a[1],a[2]);}return default;});
		Classes.Add(typeof(WorldFlair),nameof(WorldFlair),a=>{switch(a.Length){case 0:return WorldFlair.New();}return default;});
		Classes.Add(typeof(WorldFlair_Layer),nameof(WorldFlair_Layer),a=>{switch(a.Length){case 0:return WorldFlair_Layer.New();}return default;});
		Classes.Add(typeof(WorldFlotilla),nameof(WorldFlotilla),a=>{switch(a.Length){case 0:return WorldFlotilla.New();}return default;});
		Classes.Add(typeof(WorldInterior),nameof(WorldInterior),a=>{switch(a.Length){case 0:return WorldInterior.New();}return default;});
		Classes.Add(typeof(WorldPod),nameof(WorldPod),a=>{switch(a.Length){case 0:return WorldPod.New();}return default;});
		Classes.Add(typeof(WorldSkyline),nameof(WorldSkyline),a=>{switch(a.Length){case 0:return WorldSkyline.New();}return default;});
		Classes.Add(typeof(WorldSparks),nameof(WorldSparks),a=>{switch(a.Length){case 0:return WorldSparks.New();}return default;});
		Classes.Add(typeof(WorldStage),nameof(WorldStage),a=>{switch(a.Length){case 0:return WorldStage.New();}return default;});
		Classes.Add(typeof(WorldStream),nameof(WorldStream),a=>{switch(a.Length){case 0:return WorldStream.New();}return default;});
		Classes.Add(typeof(WorldVillagers),nameof(WorldVillagers),a=>{switch(a.Length){case 0:return WorldVillagers.New();}return default;});
		// Tests are an assembly of their own that a finished game does not have.
		(System.Type.GetType("Tides.TestRegistry, Tides.Tests") ?? System.Type.GetType("Tides.TestRegistry"))?.GetMethod("Load").Invoke(null, null);
	}
}
}
